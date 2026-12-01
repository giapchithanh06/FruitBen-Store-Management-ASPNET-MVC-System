using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;

namespace ShopHoaQua.Helpers
{
    public static class UploadAnhHelper
    {
        public const int KICH_THUOC_TOI_DA = 2 * 1024 * 1024; // 2 MB
        private static readonly string[] DUOI_HOP_LE = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

        public static bool CoFile(HttpPostedFileBase file)
        {
            return file != null && file.ContentLength > 0;
        }

        public static bool HopLe(HttpPostedFileBase file, out string loi)
        {
            loi = null;
            if (!CoFile(file)) return true;

            var duoi = Path.GetExtension(file.FileName ?? "").ToLowerInvariant();
            if (!DUOI_HOP_LE.Contains(duoi) ||
                file.ContentType == null || !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            {
                loi = "Chỉ chấp nhận file ảnh .jpg, .jpeg, .png, .webp hoặc .gif.";
                return false;
            }

            if (file.ContentLength > KICH_THUOC_TOI_DA)
            {
                loi = "Ảnh không được vượt quá 2 MB.";
                return false;
            }

            return true;
        }

        public static string Luu(HttpPostedFileBase file, string thuMucVatLy, string goiYTen)
        {
            if (!CoFile(file)) return null;

            Directory.CreateDirectory(thuMucVatLy);

            var duoi = Path.GetExtension(file.FileName).ToLowerInvariant();
            var tenFile = TaoSlug(goiYTen) + "-" + Guid.NewGuid().ToString("N").Substring(0, 6) + duoi;

            var duongDan = Path.Combine(thuMucVatLy, tenFile);
            if (!LuuDaNen(file, duongDan, duoi)) file.SaveAs(duongDan);
            return tenFile;
        }

        public const int CHIEU_RONG_TOI_DA = 1200;

        /// <summary>
        /// Ảnh JPG/PNG rộng hơn 1200px thì thu nhỏ lại, JPG nén chất lượng 85 → trang tải nhanh hơn nhiều.
        /// GIF/WEBP giữ nguyên (System.Drawing không xử lý tốt 2 định dạng này). Lỗi thì trả false để lưu file gốc.
        /// </summary>
        private static bool LuuDaNen(HttpPostedFileBase file, string duongDan, string duoi)
        {
            if (duoi != ".jpg" && duoi != ".jpeg" && duoi != ".png") return false;
            try
            {
                file.InputStream.Position = 0;
                using (var goc = System.Drawing.Image.FromStream(file.InputStream))
                {
                    if (goc.Width <= CHIEU_RONG_TOI_DA && file.ContentLength < 400 * 1024)
                    {
                        file.InputStream.Position = 0;
                        return false;
                    }

                    int rong = Math.Min(goc.Width, CHIEU_RONG_TOI_DA);
                    int cao = (int)Math.Round(goc.Height * (rong / (double)goc.Width));
                    using (var moi = new System.Drawing.Bitmap(rong, cao))
                    using (var g = System.Drawing.Graphics.FromImage(moi))
                    {
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
                        g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                        if (duoi != ".png") g.Clear(System.Drawing.Color.White);
                        g.DrawImage(goc, 0, 0, rong, cao);

                        if (duoi == ".png")
                        {
                            moi.Save(duongDan, System.Drawing.Imaging.ImageFormat.Png);
                        }
                        else
                        {
                            var jpeg = System.Drawing.Imaging.ImageCodecInfo.GetImageEncoders()
                                .First(c => c.FormatID == System.Drawing.Imaging.ImageFormat.Jpeg.Guid);
                            using (var thamSo = new System.Drawing.Imaging.EncoderParameters(1))
                            {
                                thamSo.Param[0] = new System.Drawing.Imaging.EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 85L);
                                moi.Save(duongDan, jpeg, thamSo);
                            }
                        }
                    }
                }
                return true;
            }
            catch (Exception)
            {
                file.InputStream.Position = 0;
                return false;
            }
        }

        public static string TaoSlug(string chuoi)
        {
            if (string.IsNullOrWhiteSpace(chuoi)) return "anh";

            var chuan = chuoi.Trim().ToLowerInvariant()
                             .Replace('đ', 'd')
                             .Normalize(NormalizationForm.FormD);

            var sb = new StringBuilder();
            foreach (var c in chuan)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
            }

            var slug = Regex.Replace(sb.ToString(), "[^a-z0-9]+", "-").Trim('-');
            if (slug.Length > 50) slug = slug.Substring(0, 50).Trim('-');
            return slug.Length == 0 ? "anh" : slug;
        }
    }
}
