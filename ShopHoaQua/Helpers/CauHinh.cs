using System.Configuration;

namespace ShopHoaQua.Helpers
{
    /// <summary>
    /// Đọc các khoá cấu hình trong Web.config (appSettings). Chỗ nào để trống thì tính năng tương ứng tự tắt
    /// (vd: chưa có SePay_ApiToken thì không tự đối soát, admin vẫn bấm "Đã nhận tiền" bằng tay được).
    /// </summary>
    public static class CauHinh
    {
        public static string Doc(string khoa, string macDinh = "")
        {
            var v = ConfigurationManager.AppSettings[khoa];
            return string.IsNullOrWhiteSpace(v) ? macDinh : v.Trim();
        }

        public static int DocSo(string khoa, int macDinh)
        {
            int v;
            return int.TryParse(ConfigurationManager.AppSettings[khoa], out v) ? v : macDinh;
        }

        /// <summary>Địa chỉ gốc của web (dùng trong email). Để trống thì lấy theo request đầu tiên.</summary>
        public static string UrlWebsite
        {
            get
            {
                var v = Doc("UrlWebsite");
                if (v.Length == 0) v = UrlTuRequest ?? "http://localhost:44399";
                return v.TrimEnd('/');
            }
        }

        /// <summary>Được gán ở Application_BeginRequest.</summary>
        public static string UrlTuRequest { get; set; }

        // ----- Google -----
        public static string GoogleClientId => Doc("Google_ClientId");
        public static string GoogleClientSecret => Doc("Google_ClientSecret");
        public static bool CoGoogle => GoogleClientId.Length > 0 && GoogleClientSecret.Length > 0;

        // ----- Facebook -----
        public static string FacebookAppId => Doc("Facebook_AppId");
        public static string FacebookAppSecret => Doc("Facebook_AppSecret");
        public static string FacebookApiVersion => Doc("Facebook_ApiVersion", "v27.0");
        /// <summary>Facebook (chế độ Live) chỉ chấp nhận địa chỉ quay về https → dùng cổng SSL của IIS Express.</summary>
        public static string FacebookRedirectUri => Doc("Facebook_RedirectUri", "https://localhost:44300/TaiKhoan/FacebookCallback");
        public static bool CoFacebook => FacebookAppId.Length > 0 && FacebookAppSecret.Length > 0;

        /// <summary>Email giả cho tài khoản Facebook không có email (đăng ký Facebook bằng số điện thoại).</summary>
        public const string DUOI_EMAIL_FACEBOOK = "@facebook.khong-co-email.invalid";
        public static bool LaEmailGia(string email) =>
            email != null && email.EndsWith(DUOI_EMAIL_FACEBOOK, System.StringComparison.OrdinalIgnoreCase);

        // ----- SePay -----
        public static string SePayApiToken => Doc("SePay_ApiToken");
        public static string SePayWebhookApiKey => Doc("SePay_WebhookApiKey");
        public static bool CoSePay => SePayApiToken.Length > 0;

        // ----- Gemini -----
        public static string GeminiApiKey => Doc("Gemini_ApiKey");
        public static string GeminiModel => Doc("Gemini_Model", "gemini-3.8-flash");
        public static bool CoGemini => GeminiApiKey.Length > 0;

        // ----- Email (SMTP) -----
        public static string SmtpHost => Doc("Smtp_Host", "smtp.gmail.com");
        public static int SmtpPort => DocSo("Smtp_Port", 587);
        public static string SmtpUser => Doc("Smtp_User");
        public static string SmtpPass => Doc("Smtp_Password").Replace(" ", "");
        public static string SmtpTenNguoiGui => Doc("Smtp_TenNguoiGui", "FruitBen");
        public static bool CoEmail => SmtpUser.Length > 0 && SmtpPass.Length > 0;
    }
}
