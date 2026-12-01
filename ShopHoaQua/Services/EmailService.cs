using System;
using System.Data.Entity;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Hosting;
using ShopHoaQua.Data;
using ShopHoaQua.Helpers;
using ShopHoaQua.Models;

namespace ShopHoaQua.Services
{
    /// <summary>
    /// Gửi email qua SMTP (Gmail: bật xác minh 2 bước rồi tạo "Mật khẩu ứng dụng", dán vào Smtp_Password).
    /// Email được gửi ở luồng nền nên không làm chậm trang. Chưa cấu hình SMTP thì bỏ qua, không báo lỗi.
    /// </summary>
    public static class EmailService
    {
        public static void Gui(string den, string tieuDe, string noiDungHtml)
        {
            if (!CauHinh.CoEmail || string.IsNullOrWhiteSpace(den)) return;
            ChayNen(() => GuiNgay(den, tieuDe, noiDungHtml));
        }

        private static void GuiNgay(string den, string tieuDe, string noiDungHtml)
        {
            try
            {
                using (var thu = new MailMessage())
                using (var smtp = new SmtpClient(CauHinh.SmtpHost, CauHinh.SmtpPort))
                {
                    thu.From = new MailAddress(CauHinh.SmtpUser, CauHinh.SmtpTenNguoiGui, Encoding.UTF8);
                    thu.To.Add(den);
                    thu.Subject = tieuDe;
                    thu.SubjectEncoding = Encoding.UTF8;
                    thu.Body = KhungEmail(tieuDe, noiDungHtml);
                    thu.BodyEncoding = Encoding.UTF8;
                    thu.IsBodyHtml = true;

                    smtp.EnableSsl = true;
                    smtp.Credentials = new NetworkCredential(CauHinh.SmtpUser, CauHinh.SmtpPass);
                    smtp.Send(thu);
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError("EmailService: " + ex.Message);
            }
        }

        private static void ChayNen(Action viec)
        {
            if (HostingEnvironment.IsHosted)
                HostingEnvironment.QueueBackgroundWorkItem(_ => viec());
            else
                Task.Run(viec);
        }

        // ===================== EMAIL ĐƠN HÀNG =====================

        public static void GuiDatHang(int donHangId) => GuiTheoDon(donHangId, "dat");
        public static void GuiCapNhatDon(int donHangId) => GuiTheoDon(donHangId, "capnhat");
        public static void GuiDaThanhToan(int donHangId) => GuiTheoDon(donHangId, "thanhtoan");

        private static void GuiTheoDon(int donHangId, string loai)
        {
            if (!CauHinh.CoEmail) return;
            ChayNen(() =>
            {
                try
                {
                    using (var db = new ShopHoaQuaContext())
                    {
                        var dh = db.DonHangs.Include(d => d.ChiTietDonHangs.Select(c => c.SanPham))
                                   .FirstOrDefault(d => d.DonHangId == donHangId);
                        if (dh == null) return;

                        var den = dh.Email;
                        if (string.IsNullOrWhiteSpace(den) && dh.TaiKhoanId.HasValue)
                            den = db.TaiKhoans.Where(t => t.TaiKhoanId == dh.TaiKhoanId).Select(t => t.Email).FirstOrDefault();
                        if (string.IsNullOrWhiteSpace(den)) return;

                        string tieuDe, loiMo;
                        switch (loai)
                        {
                            case "dat":
                                tieuDe = $"FruitBen - Đã nhận đơn {dh.MaHienThi}";
                                loiMo = dh.TrangThai == TrangThaiDonHang.ChoThanhToan
                                    ? $"Đơn của bạn đang chờ chuyển khoản. Vui lòng chuyển <b>{dh.TongTien:#,##0}đ</b> với nội dung <b>{dh.NoiDungChuyenKhoan}</b> trong {QrThanhToan.SO_PHUT_HIEU_LUC} phút."
                                    : "Cảm ơn bạn đã đặt hàng! FruitBen sẽ gọi điện xác nhận và giao hàng sớm nhất.";
                                break;
                            case "thanhtoan":
                                tieuDe = $"FruitBen - Đơn {dh.MaHienThi} đã thanh toán";
                                loiMo = $"FruitBen đã nhận được <b>{dh.TongTien:#,##0}đ</b>. Đơn hàng đang được chuẩn bị để giao.";
                                break;
                            default:
                                tieuDe = $"FruitBen - Đơn {dh.MaHienThi}: {dh.TrangThai}";
                                loiMo = $"Đơn hàng của bạn vừa chuyển sang trạng thái <b>{dh.TrangThai}</b>.";
                                break;
                        }

                        var sb = new StringBuilder();
                        sb.Append($"<p>Xin chào <b>{HttpUtility.HtmlEncode(dh.HoTenNguoiNhan)}</b>,</p><p>{loiMo}</p>");
                        sb.Append("<table style='width:100%;border-collapse:collapse;font-size:14px'>");
                        foreach (var ct in dh.ChiTietDonHangs)
                        {
                            sb.Append($"<tr><td style='padding:6px 0;border-bottom:1px solid #eee'>{HttpUtility.HtmlEncode(ct.SanPham?.TenSanPham)} × {ct.SoLuong} kg</td>" +
                                      $"<td style='padding:6px 0;border-bottom:1px solid #eee;text-align:right'>{ct.ThanhTien:#,##0}đ</td></tr>");
                        }
                        sb.Append($"<tr><td style='padding:6px 0'>Phí vận chuyển</td><td style='text-align:right'>{dh.PhiVanChuyen:#,##0}đ</td></tr>");
                        if (dh.GiamGia > 0)
                            sb.Append($"<tr><td style='padding:6px 0'>Giảm giá</td><td style='text-align:right'>-{dh.GiamGia:#,##0}đ</td></tr>");
                        sb.Append($"<tr><td style='padding:8px 0;font-weight:bold'>Tổng cộng</td><td style='text-align:right;font-weight:bold;color:#F28123'>{dh.TongTien:#,##0}đ</td></tr></table>");
                        sb.Append($"<p>Giao đến: {HttpUtility.HtmlEncode(dh.DiaChiDayDu)}</p>");
                        sb.Append($"<p><a href='{CauHinh.UrlWebsite}/DonHang/TraCuu?maDon={dh.MaHienThi}' style='background:#F28123;color:#fff;padding:10px 18px;border-radius:8px;text-decoration:none'>Theo dõi đơn hàng</a></p>");

                        GuiNgay(den, tieuDe, sb.ToString());
                    }
                }
                catch (Exception ex)
                {
                    Trace.TraceError("EmailService.GuiTheoDon: " + ex.Message);
                }
            });
        }

        private static string KhungEmail(string tieuDe, string noiDung)
        {
            return "<div style='font-family:Segoe UI,Arial,sans-serif;max-width:560px;margin:auto;border:1px solid #eee;border-radius:12px;overflow:hidden'>" +
                   "<div style='background:#051922;color:#fff;padding:18px 24px;font-size:20px;font-weight:bold'>Fruit<span style='color:#F28123'>Ben</span></div>" +
                   $"<div style='padding:20px 24px;color:#333;line-height:1.6'><h2 style='font-size:18px;margin-top:0'>{HttpUtility.HtmlEncode(tieuDe)}</h2>{noiDung}</div>" +
                   "<div style='background:#f7f7f7;padding:12px 24px;font-size:12px;color:#888'>FruitBen · 140 Lê Trọng Tấn, TP. Hồ Chí Minh · 1900 1234</div></div>";
        }
    }
}
