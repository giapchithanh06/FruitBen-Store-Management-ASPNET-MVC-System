using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Mvc;
using ShopHoaQua.Data;
using ShopHoaQua.Helpers;
using ShopHoaQua.Models;
using ShopHoaQua.Services;

namespace ShopHoaQua.Controllers
{
    public class CauHoiChatViewModel
    {
        public string TinNhan { get; set; }
        public List<TinNhanChat> LichSu { get; set; } = new List<TinNhanChat>();
    }

    /// <summary>
    /// Trợ lý AI "Bé Ben" tư vấn trái cây. Server đưa danh sách sản phẩm THẬT (giá, tồn kho, khuyến mãi),
    /// chính sách giao hàng và mã giảm giá vào ngữ cảnh để Gemini trả lời đúng với cửa hàng.
    /// AI nhắc tới sản phẩm bằng thẻ [[SP:id]] → server đổi thành thẻ sản phẩm có ảnh, giá, link.
    /// </summary>
    public class ChatBotController : Controller
    {
        private ShopHoaQuaContext db = new ShopHoaQuaContext();

        private const int SO_TIN_TOI_DA_MOI_10_PHUT = 25;
        private const int DO_DAI_TOI_DA = 600;
        private static readonly Regex TheSanPham = new Regex(@"\[\[SP:(\d+)\]\]", RegexOptions.Compiled);

        // POST: /ChatBot/Hoi
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ValidateInput(false)] // khách có thể gõ "<3"; chatbox.js luôn escape HTML trước khi hiển thị
        public async Task<JsonResult> Hoi(CauHoiChatViewModel model)
        {
            var cauHoi = (model?.TinNhan ?? "").Trim();
            if (cauHoi.Length == 0) return Json(new { ok = false, traLoi = "Bạn muốn hỏi gì nè?" });
            if (cauHoi.Length > DO_DAI_TOI_DA) cauHoi = cauHoi.Substring(0, DO_DAI_TOI_DA);

            if (!ConLuot()) return Json(new { ok = false, traLoi = "Bạn hỏi hơi nhanh rồi 😅 Nghỉ vài phút rồi hỏi tiếp nhé, hoặc gọi 1900 1234." });

            var sanPham = db.SanPhams.Where(sp => sp.ConHang).OrderBy(sp => sp.Loai).ThenBy(sp => sp.TenSanPham).ToList();

            if (!CauHinh.CoGemini)
                return Json(TaoKetQua(TraLoiKhongCoAI(cauHoi, sanPham), sanPham, true));

            // Lịch sử hội thoại do trình duyệt gửi lên: chỉ giữ 10 tin gần nhất, cắt ngắn từng tin
            var hoiThoai = (model.LichSu ?? new List<TinNhanChat>())
                .Where(t => t != null && !string.IsNullOrWhiteSpace(t.NoiDung))
                .Select(t => new TinNhanChat
                {
                    Vai = t.Vai == "model" ? "model" : "user",
                    NoiDung = t.NoiDung.Length > 1500 ? t.NoiDung.Substring(0, 1500) : t.NoiDung
                })
                .Reverse().Take(10).Reverse().ToList();
            // Gemini yêu cầu hội thoại bắt đầu bằng tin của người dùng
            while (hoiThoai.Count > 0 && hoiThoai[0].Vai != "user") hoiThoai.RemoveAt(0);
            hoiThoai.Add(new TinNhanChat { Vai = "user", NoiDung = cauHoi });

            try
            {
                var traLoi = await GeminiService.HoiAsync(TaoChiDan(sanPham), hoiThoai);
                if (string.IsNullOrWhiteSpace(traLoi))
                    traLoi = "Mình chưa nghĩ ra câu trả lời phù hợp, bạn hỏi lại theo cách khác giúp mình nhé!";
                return Json(TaoKetQua(traLoi, sanPham, false));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("ChatBot: " + ex.Message);
                return Json(TaoKetQua(TraLoiKhongCoAI(cauHoi, sanPham), sanPham, true));
            }
        }

        private object TaoKetQua(string traLoi, List<SanPham> sanPham, bool cheDoDonGian)
        {
            var ids = TheSanPham.Matches(traLoi).Cast<Match>().Select(m => int.Parse(m.Groups[1].Value)).Distinct().Take(4).ToList();
            var tuDien = sanPham.ToDictionary(s => s.SanPhamId);
            var the = ids.Where(tuDien.ContainsKey).Select(i => tuDien[i]).Select(sp => new
            {
                id = sp.SanPhamId,
                ten = sp.TenSanPham,
                gia = sp.Gia,
                giaCu = sp.DangGiamGia ? sp.GiaCu : null,
                het = sp.SoLuongTon <= 0,
                anh = Url.Content("~/assets/img/products/" + sp.HinhAnh),
                url = Url.SanPham(sp.SanPhamId, sp.TenSanPham)
            }).ToList();

            // Bỏ thẻ [[SP:id]] khỏi chữ. AI thường viết "Tên sản phẩm [[SP:3]]" nên chỉ chèn tên
            // khi ngay trước thẻ CHƯA có tên sản phẩm (tránh lặp "Mận Úc Mận Úc").
            var vanBan = TheSanPham.Replace(traLoi, m =>
            {
                SanPham sp;
                if (!tuDien.TryGetValue(int.Parse(m.Groups[1].Value), out sp)) return "";
                var truoc = traLoi.Substring(0, m.Index).TrimEnd(' ', '*', '(', ':');
                return truoc.EndsWith(sp.TenSanPham, StringComparison.OrdinalIgnoreCase) ? "" : sp.TenSanPham;
            });
            vanBan = Regex.Replace(vanBan, @"[ \t]{2,}", " ").Replace(" :", ":").Replace(" ,", ",").Replace(" .", ".");

            return new { ok = true, traLoi = vanBan.Trim(), sanPham = the, cheDoDonGian };
        }

        private string TaoChiDan(List<SanPham> sanPham)
        {
            var homNay = DateTime.Today;
            var ma = db.MaGiamGias
                .Where(m => m.KichHoat
                            && (m.NgayBatDau == null || m.NgayBatDau <= homNay)
                            && (m.NgayKetThuc == null || m.NgayKetThuc >= homNay)
                            && (m.SoLuong == null || m.DaDung < m.SoLuong))
                .OrderBy(m => m.DonToiThieu).Take(5).ToList();

            var sb = new StringBuilder();
            sb.AppendLine("Bạn là \"Bé Ben\", trợ lý tư vấn của FruitBen - cửa hàng trái cây tươi online tại TP. Hồ Chí Minh.");
            sb.AppendLine("Luôn trả lời bằng tiếng Việt, thân thiện, ngắn gọn (tối đa khoảng 120 từ), xưng \"mình\" và gọi khách là \"bạn\".");
            sb.AppendLine("Chỉ tư vấn về trái cây, dinh dưỡng, cách chọn/bảo quản/chế biến trái cây, và việc mua hàng tại FruitBen. Câu hỏi ngoài phạm vi thì lịch sự từ chối và quay về trái cây.");
            sb.AppendLine("CHỈ giới thiệu sản phẩm có trong danh sách bên dưới, đúng giá và tình trạng còn hàng. Không bịa sản phẩm, giá hay chương trình khuyến mãi.");
            sb.AppendLine("Khi nhắc tới một sản phẩm, viết đúng thẻ [[SP:<id>]] ngay sau tên sản phẩm (ví dụ: Dâu tây Đà Lạt [[SP:3]]). Tối đa 4 sản phẩm mỗi câu trả lời. Hệ thống sẽ hiển thị thẻ có ảnh và nút mua.");
            sb.AppendLine("Không dùng bảng hay tiêu đề markdown; có thể dùng gạch đầu dòng \"- \" và **chữ đậm**.");
            sb.AppendLine("Không tư vấn y khoa chuyên sâu; với bệnh lý (tiểu đường, dị ứng...) chỉ gợi ý chung và khuyên hỏi bác sĩ.");
            sb.AppendLine("Không bao giờ hỏi hay ghi nhận mật khẩu, số thẻ, mã OTP của khách.");
            sb.AppendLine();
            sb.AppendLine("THÔNG TIN CỬA HÀNG:");
            sb.AppendLine("- Hotline 1900 1234 (8:00-21:00), email fruitben@gmail.com, địa chỉ 140 Lê Trọng Tấn, Phường Tây Thạnh, TP. Hồ Chí Minh.");
            sb.AppendLine($"- Phí giao hàng: nội thành TP.HCM {CauHinhVanChuyen.PHI_NOI_THANH:#,##0}đ, tỉnh khác {CauHinhVanChuyen.PHI_TINH_KHAC:#,##0}đ, MIỄN PHÍ giao hàng cho đơn từ {CauHinhVanChuyen.MIEN_PHI_TU:#,##0}đ (áp dụng cho MỌI tỉnh thành, không chỉ nội thành).");
            sb.AppendLine($"- Thanh toán: COD (trả tiền khi nhận) hoặc chuyển khoản QR (tự xác nhận trong vài giây, giữ đơn {QrThanhToan.SO_PHUT_HIEU_LUC} phút).");
            sb.AppendLine("- Đổi trả: trái cây dập, hỏng khi nhận được đổi mới hoặc hoàn tiền trong 24 giờ (chụp ảnh gửi cửa hàng).");
            sb.AppendLine("- Giá bán tính theo kg. Khách tra cứu đơn tại mục \"Tra cứu đơn hàng\" bằng mã đơn + số điện thoại.");
            if (ma.Any())
            {
                sb.AppendLine("- Mã giảm giá đang dùng được:");
                foreach (var m in ma)
                    sb.AppendLine($"  + {m.Ma}: {m.MoTaGiaTri}" + (m.DonToiThieu > 0 ? $", đơn từ {m.DonToiThieu:#,##0}đ" : "")
                                  + (m.NgayKetThuc.HasValue ? $", hạn {m.NgayKetThuc:dd/MM/yyyy}" : ""));
            }
            sb.AppendLine();
            sb.AppendLine("DANH SÁCH SẢN PHẨM (id | tên | loại | giá/kg | tồn kho | ghi chú):");
            foreach (var sp in sanPham)
            {
                var moTa = (sp.MoTa ?? "").Replace("\r", " ").Replace("\n", " ");
                if (moTa.Length > 140) moTa = moTa.Substring(0, 140) + "...";
                sb.AppendLine($"{sp.SanPhamId} | {sp.TenSanPham} | {sp.Loai} | {sp.Gia:#,##0}đ"
                              + (sp.DangGiamGia ? $" (giảm {sp.PhanTramGiam}% từ {sp.GiaCu:#,##0}đ)" : "")
                              + $" | {(sp.SoLuongTon > 0 ? "còn " + sp.SoLuongTon + " kg" : "HẾT HÀNG")}"
                              + (moTa.Length > 0 ? " | " + moTa : ""));
            }
            return sb.ToString();
        }

        /// <summary>Khi chưa có API key Gemini (hoặc Gemini lỗi): tìm sản phẩm theo từ khoá để vẫn trả lời được.</summary>
        private static string TraLoiKhongCoAI(string cauHoi, List<SanPham> sanPham)
        {
            var q = BoDau(cauHoi.ToLowerInvariant());

            if (q.Contains("ship") || q.Contains("giao hang") || q.Contains("van chuyen") || q.Contains("phi"))
                return $"Phí giao hàng nội thành TP.HCM là {CauHinhVanChuyen.PHI_NOI_THANH:#,##0}đ, tỉnh khác {CauHinhVanChuyen.PHI_TINH_KHAC:#,##0}đ. Đơn từ {CauHinhVanChuyen.MIEN_PHI_TU:#,##0}đ được miễn phí giao hàng nhé!";
            if (q.Contains("thanh toan") || q.Contains("chuyen khoan") || q.Contains("qr"))
                return "FruitBen nhận thanh toán khi nhận hàng (COD) hoặc chuyển khoản QR. Chuyển khoản xong hệ thống tự xác nhận đơn trong vài giây.";
            if (q.Contains("doi tra") || q.Contains("hoan tien") || q.Contains("hong") || q.Contains("dap"))
                return "Trái cây bị dập, hỏng khi nhận được FruitBen đổi mới hoặc hoàn tiền trong 24 giờ. Bạn chụp ảnh và gọi 1900 1234 giúp mình nhé.";

            var tu = q.Split(new[] { ' ', ',', '.', '?', '!' }, StringSplitOptions.RemoveEmptyEntries).Where(t => t.Length >= 2).ToList();
            var khop = sanPham
                .Select(sp => new { sp, diem = tu.Count(t => BoDau((sp.TenSanPham + " " + sp.Loai).ToLowerInvariant()).Contains(t)) })
                .Where(x => x.diem > 0).OrderByDescending(x => x.diem).ThenByDescending(x => x.sp.DangGiamGia)
                .Take(3).Select(x => x.sp).ToList();

            if (q.Contains("giam gia") || q.Contains("khuyen mai") || q.Contains("sale") || q.Contains("re"))
                khop = sanPham.Where(sp => sp.DangGiamGia && sp.SoLuongTon > 0).OrderByDescending(sp => sp.PhanTramGiam).Take(3).ToList();

            if (!khop.Any())
                khop = sanPham.Where(sp => sp.SoLuongTon > 0).OrderByDescending(sp => sp.DangGiamGia).ThenBy(sp => sp.Gia).Take(3).ToList();

            return "Mình gợi ý bạn vài loại trái cây đang có ở FruitBen nè:\n"
                   + string.Join("\n", khop.Select(sp => $"- {sp.TenSanPham} [[SP:{sp.SanPhamId}]]: {sp.Gia:#,##0}đ/kg"
                                                         + (sp.DangGiamGia ? $" (đang giảm {sp.PhanTramGiam}%)" : "")))
                   + "\nBạn cần tư vấn kỹ hơn thì gọi 1900 1234 nhé!";
        }

        private static string BoDau(string s)
        {
            var chuan = s.Replace('đ', 'd').Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (var c in chuan)
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark) sb.Append(c);
            return sb.ToString();
        }

        /// <summary>Giới hạn số câu hỏi mỗi phiên trong 10 phút (tránh bị gọi API liên tục tốn hạn mức).</summary>
        private bool ConLuot()
        {
            var ds = Session["ChatBot.LanHoi"] as List<DateTime> ?? new List<DateTime>();
            ds.RemoveAll(t => t < DateTime.Now.AddMinutes(-10));
            if (ds.Count >= SO_TIN_TOI_DA_MOI_10_PHUT) return false;
            ds.Add(DateTime.Now);
            Session["ChatBot.LanHoi"] = ds;
            return true;
        }

        protected override void Dispose(bool disposing)
        {
            db.Dispose();
            base.Dispose(disposing);
        }
    }
}
