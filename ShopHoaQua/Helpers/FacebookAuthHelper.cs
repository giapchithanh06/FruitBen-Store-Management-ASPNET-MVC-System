using System;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace ShopHoaQua.Helpers
{
    public class ThongTinFacebook
    {
        public string Id { get; set; }      // ID người dùng theo ứng dụng (app-scoped)
        public string Email { get; set; }   // Có thể trống: tài khoản đăng ký bằng số điện thoại hoặc khách không cho phép email
        public string HoTen { get; set; }
        public string Anh { get; set; }
    }

    /// <summary>
    /// Đăng nhập Facebook theo OAuth 2.0 "Authorization Code" (manual flow, không cần SDK / NuGet):
    /// 1. Chuyển khách sang hộp thoại đăng nhập Facebook (TaoLinkDangNhap)
    /// 2. Facebook trả về /TaiKhoan/FacebookCallback?code=...&state=...
    /// 3. Server đổi code lấy access_token rồi hỏi /me (LayThongTinAsync), kèm appsecret_proof.
    /// </summary>
    public static class FacebookAuthHelper
    {
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };

        private static string Graph => "https://graph.facebook.com/" + CauHinh.FacebookApiVersion;

        public static string TaoLinkDangNhap(string redirectUri, string state)
        {
            return "https://www.facebook.com/" + CauHinh.FacebookApiVersion + "/dialog/oauth"
                   + "?client_id=" + Uri.EscapeDataString(CauHinh.FacebookAppId)
                   + "&redirect_uri=" + Uri.EscapeDataString(redirectUri)
                   + "&state=" + Uri.EscapeDataString(state)
                   + "&response_type=code"
                   + "&scope=" + Uri.EscapeDataString("public_profile,email");
        }

        public static async Task<ThongTinFacebook> LayThongTinAsync(string code, string redirectUri)
        {
            // Đổi code -> access token (gọi từ server, app secret không bao giờ xuống trình duyệt)
            var urlToken = Graph + "/oauth/access_token"
                           + "?client_id=" + Uri.EscapeDataString(CauHinh.FacebookAppId)
                           + "&redirect_uri=" + Uri.EscapeDataString(redirectUri)
                           + "&client_secret=" + Uri.EscapeDataString(CauHinh.FacebookAppSecret)
                           + "&code=" + Uri.EscapeDataString(code);

            string token;
            using (var res = await Http.GetAsync(urlToken).ConfigureAwait(false))
            {
                var json = await res.Content.ReadAsStringAsync().ConfigureAwait(false);
                if (!res.IsSuccessStatusCode) throw new Exception("Facebook từ chối mã đăng nhập: " + json);
                token = JObject.Parse(json)["access_token"]?.ToString();
            }
            if (string.IsNullOrEmpty(token)) throw new Exception("Facebook không trả về access_token.");

            // appsecret_proof: chứng minh request đến từ server có app secret (Facebook khuyến nghị)
            string proof;
            using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(CauHinh.FacebookAppSecret)))
                proof = BitConverter.ToString(hmac.ComputeHash(Encoding.UTF8.GetBytes(token))).Replace("-", "").ToLowerInvariant();

            var urlMe = Graph + "/me?fields=" + Uri.EscapeDataString("id,name,email,picture.width(200).height(200)")
                        + "&access_token=" + Uri.EscapeDataString(token)
                        + "&appsecret_proof=" + proof;

            using (var res = await Http.GetAsync(urlMe).ConfigureAwait(false))
            {
                var json = await res.Content.ReadAsStringAsync().ConfigureAwait(false);
                if (!res.IsSuccessStatusCode) throw new Exception("Không lấy được thông tin tài khoản Facebook: " + json);
                var u = JObject.Parse(json);
                return new ThongTinFacebook
                {
                    Id = u["id"]?.ToString(),
                    Email = u["email"]?.ToString(),
                    HoTen = u["name"]?.ToString(),
                    Anh = u["picture"]?["data"]?["url"]?.ToString()
                };
            }
        }
    }
}
