using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace ShopHoaQua.Helpers
{
    public class ThongTinGoogle
    {
        public string Id { get; set; }        // "sub" - mã duy nhất của tài khoản Google
        public string Email { get; set; }
        public bool EmailDaXacMinh { get; set; }
        public string HoTen { get; set; }
        public string Anh { get; set; }
    }

    /// <summary>
    /// Đăng nhập Google theo chuẩn OAuth 2.0 "Authorization Code" (tự viết bằng HttpClient, không cần thêm gói NuGet).
    /// 1. Chuyển khách sang trang chọn tài khoản Google (TaoLinkDangNhap)
    /// 2. Google trả về /TaiKhoan/GoogleCallback?code=...&state=...
    /// 3. Server đổi code lấy access_token rồi hỏi thông tin người dùng (LayThongTinAsync)
    /// </summary>
    public static class GoogleAuthHelper
    {
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };

        public static string TaoLinkDangNhap(string redirectUri, string state)
        {
            return "https://accounts.google.com/o/oauth2/v2/auth"
                   + "?client_id=" + Uri.EscapeDataString(CauHinh.GoogleClientId)
                   + "&redirect_uri=" + Uri.EscapeDataString(redirectUri)
                   + "&response_type=code"
                   + "&scope=" + Uri.EscapeDataString("openid email profile")
                   + "&state=" + Uri.EscapeDataString(state)
                   + "&prompt=select_account";
        }

        public static async Task<ThongTinGoogle> LayThongTinAsync(string code, string redirectUri)
        {
            // Đổi code -> token
            var form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                { "code", code },
                { "client_id", CauHinh.GoogleClientId },
                { "client_secret", CauHinh.GoogleClientSecret },
                { "redirect_uri", redirectUri },
                { "grant_type", "authorization_code" }
            });

            string accessToken;
            using (var res = await Http.PostAsync("https://oauth2.googleapis.com/token", form).ConfigureAwait(false))
            {
                var json = await res.Content.ReadAsStringAsync().ConfigureAwait(false);
                if (!res.IsSuccessStatusCode) throw new Exception("Google từ chối mã đăng nhập: " + json);
                accessToken = JObject.Parse(json)["access_token"]?.ToString();
            }
            if (string.IsNullOrEmpty(accessToken)) throw new Exception("Google không trả về access_token.");

            // Hỏi thông tin người dùng (gọi trực tiếp tới Google qua HTTPS nên không cần tự kiểm chữ ký JWT)
            using (var req = new HttpRequestMessage(HttpMethod.Get, "https://openidconnect.googleapis.com/v1/userinfo"))
            {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
                using (var res = await Http.SendAsync(req).ConfigureAwait(false))
                {
                    var json = await res.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (!res.IsSuccessStatusCode) throw new Exception("Không lấy được thông tin tài khoản Google: " + json);
                    var u = JObject.Parse(json);
                    return new ThongTinGoogle
                    {
                        Id = u["sub"]?.ToString(),
                        Email = u["email"]?.ToString(),
                        EmailDaXacMinh = u["email_verified"]?.Value<bool>() ?? false,
                        HoTen = u["name"]?.ToString(),
                        Anh = u["picture"]?.ToString()
                    };
                }
            }
        }
    }
}
