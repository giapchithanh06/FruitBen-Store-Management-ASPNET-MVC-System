using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using ShopHoaQua.Data;
using ShopHoaQua.Helpers;
using ShopHoaQua.Models;

namespace ShopHoaQua.Services
{
    /// <summary>Một giao dịch tiền VÀO tài khoản (chuẩn hoá từ API hoặc webhook của SePay).</summary>
    public class GiaoDichVao
    {
        public string Id { get; set; }
        public decimal SoTien { get; set; }
        public string NoiDung { get; set; }
        public string MaThamChieu { get; set; }
        public DateTime? Ngay { get; set; }
    }

    /// <summary>
    /// Tự động xác nhận chuyển khoản qua SePay (https://my.sepay.vn).
    /// 2 cách nhận giao dịch, dùng cách nào cũng được:
    ///  1. GỌI API (chạy được ngay trên localhost): web tự hỏi SePay danh sách giao dịch mới
    ///     mỗi khi khách đang mở trang QR (vài giây/lần) và mỗi phút một lần ở luồng nền.
    ///  2. WEBHOOK (khi web đã đưa lên mạng): SePay gọi POST /api/sepay/webhook ngay khi tiền vào.
    /// Giao dịch nào cũng được lưu vào bảng GiaoDichNganHangs (MaGiaoDich là UNIQUE) nên không bao giờ xử lý trùng.
    /// </summary>
    public static class SePayService
    {
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        private static readonly SemaphoreSlim KhoaGoi = new SemaphoreSlim(1, 1);
        private static DateTime _lanGoiCuoi = DateTime.MinValue;
        private const int GIAY_GIUA_2_LAN_GOI = 5;

        /// <summary>Mã đơn trong nội dung chuyển khoản: FB + 5 chữ số (ngân hàng có thể bỏ dấu cách nên tìm cả "FRUITBENFB00012").</summary>
        private static readonly Regex MaDonRegex = new Regex(@"FB(\d{5})", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static string LoiGanNhat { get; private set; }
        public static DateTime? LanKiemTraCuoi { get; private set; }

        /// <summary>Hỏi SePay các giao dịch mới rồi xử lý. Tự giãn cách tối thiểu vài giây giữa 2 lần gọi.</summary>
        public static async Task KiemTraGiaoDichMoiAsync(bool boQuaGianCach = false)
        {
            if (!CauHinh.CoSePay) return;
            if (!boQuaGianCach && (DateTime.Now - _lanGoiCuoi).TotalSeconds < GIAY_GIUA_2_LAN_GOI) return;
            if (!await KhoaGoi.WaitAsync(0).ConfigureAwait(false)) return; // đang có luồng khác gọi

            try
            {
                _lanGoiCuoi = DateTime.Now;
                var ds = await LayGiaoDichAsync().ConfigureAwait(false);
                LanKiemTraCuoi = DateTime.Now;
                LoiGanNhat = null;
                foreach (var gd in ds) XuLyGiaoDich(gd);
            }
            catch (Exception ex)
            {
                LoiGanNhat = ex.Message;
                Trace.TraceError("SePay: " + ex.Message);
            }
            finally
            {
                KhoaGoi.Release();
            }
        }

        private static async Task<List<GiaoDichVao>> LayGiaoDichAsync()
        {
            var url = CauHinh.Doc("SePay_ApiUrl", "https://my.sepay.vn/userapi/transactions/list")
                      + "?account_number=" + Uri.EscapeDataString(QrThanhToan.SoTaiKhoan)
                      + "&limit=50"
                      + "&transaction_date_min=" + DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd");

            using (var req = new HttpRequestMessage(HttpMethod.Get, url))
            {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CauHinh.SePayApiToken);
                req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                using (var res = await Http.SendAsync(req).ConfigureAwait(false))
                {
                    var body = await res.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (!res.IsSuccessStatusCode)
                        throw new Exception($"SePay trả về HTTP {(int)res.StatusCode}: {CatNgan(body)}");
                    return DocDanhSach(body);
                }
            }
        }

        /// <summary>Đọc được cả định dạng API v1 ("transactions", số tiền dạng chuỗi) lẫn v2 ("data", số tiền dạng số).</summary>
        public static List<GiaoDichVao> DocDanhSach(string json)
        {
            var goc = JObject.Parse(json);
            var mang = (goc["transactions"] ?? goc["data"]) as JArray;
            if (mang == null)
            {
                var loi = goc["error"]?.ToString() ?? goc["message"]?.ToString() ?? CatNgan(json);
                throw new Exception("Không đọc được danh sách giao dịch SePay: " + loi);
            }

            var ds = new List<GiaoDichVao>();
            foreach (var t in mang)
            {
                var soTien = DocTien(t["amount_in"]);
                if (soTien <= 0) continue; // chỉ lấy tiền vào
                ds.Add(new GiaoDichVao
                {
                    Id = t["id"]?.ToString(),
                    SoTien = soTien,
                    NoiDung = t["transaction_content"]?.ToString(),
                    MaThamChieu = t["reference_number"]?.ToString(),
                    Ngay = DocNgay(t["transaction_date"]?.ToString())
                });
            }
            return ds;
        }

        /// <summary>Đọc payload webhook SePay (biến động số dư).</summary>
        public static GiaoDichVao DocWebhook(JObject p)
        {
            if (p == null) return null;
            if (!string.Equals(p["transferType"]?.ToString(), "in", StringComparison.OrdinalIgnoreCase)) return null;
            return new GiaoDichVao
            {
                Id = p["id"]?.ToString(),
                SoTien = DocTien(p["transferAmount"]),
                NoiDung = (p["content"]?.ToString() ?? "") + " " + (p["code"]?.ToString() ?? ""),
                MaThamChieu = p["referenceCode"]?.ToString(),
                Ngay = DocNgay(p["transactionDate"]?.ToString())
            };
        }

        /// <summary>
        /// Lưu giao dịch (bỏ qua nếu đã có) → tìm mã đơn trong nội dung → kiểm tra số tiền → xác nhận thanh toán + trừ kho.
        /// Trả về câu mô tả kết quả.
        /// </summary>
        public static string XuLyGiaoDich(GiaoDichVao gd)
        {
            if (gd == null || string.IsNullOrEmpty(gd.Id)) return "Thiếu mã giao dịch.";

            using (var db = new ShopHoaQuaContext())
            {
                if (db.GiaoDichNganHangs.Any(x => x.MaGiaoDich == gd.Id)) return "Giao dịch đã xử lý trước đó.";

                var banGhi = new GiaoDichNganHang
                {
                    MaGiaoDich = gd.Id,
                    SoTien = gd.SoTien,
                    NoiDung = gd.NoiDung,
                    MaThamChieu = gd.MaThamChieu?.Length > 100 ? gd.MaThamChieu.Substring(0, 100) : gd.MaThamChieu,
                    NgayGiaoDich = gd.Ngay,
                    NgayNhan = DateTime.Now
                };

                var khop = MaDonRegex.Match(gd.NoiDung ?? "");
                DonHang dh = null;
                if (khop.Success)
                {
                    int id = int.Parse(khop.Groups[1].Value);
                    dh = db.DonHangs.FirstOrDefault(d => d.DonHangId == id);
                }

                if (dh == null) banGhi.KetQua = "Không tìm thấy mã đơn trong nội dung chuyển khoản.";
                else
                {
                    banGhi.DonHangId = dh.DonHangId;
                    if (dh.DaThanhToan) banGhi.KetQua = "Đơn đã thanh toán trước đó (chuyển trùng?).";
                    else if (dh.TrangThai == TrangThaiDonHang.DaHuy) banGhi.KetQua = "Đơn đã huỷ - cần hoàn tiền cho khách.";
                    else if (gd.SoTien < dh.TongTien) banGhi.KetQua = $"Chuyển thiếu: nhận {gd.SoTien:#,##0}đ / cần {dh.TongTien:#,##0}đ.";
                }

                // Lưu trước để khoá giao dịch (UNIQUE) - 2 luồng cùng xử lý thì luồng sau bị lỗi trùng và dừng
                db.GiaoDichNganHangs.Add(banGhi);
                try { db.SaveChanges(); }
                catch (Exception) { return "Giao dịch đang được xử lý ở luồng khác."; }

                if (banGhi.KetQua == null && dh != null)
                {
                    var kq = new DonHangService(db).XacNhanThanhToan(dh.DonHangId, gd.Id, "SePay (tự động)");
                    banGhi.KetQua = kq.ThongBao;
                    db.SaveChanges();
                }
                return banGhi.KetQua;
            }
        }

        private static decimal DocTien(JToken t)
        {
            if (t == null || t.Type == JTokenType.Null) return 0;
            decimal v;
            return decimal.TryParse(t.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out v) ? v : 0;
        }

        private static DateTime? DocNgay(string s)
        {
            DateTime d;
            if (DateTime.TryParseExact(s, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) return d;
            if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) return d;
            return null;
        }

        private static string CatNgan(string s) => s == null ? "" : (s.Length > 200 ? s.Substring(0, 200) + "..." : s);
    }
}
