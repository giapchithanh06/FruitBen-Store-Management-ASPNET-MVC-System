using System;
using System.Linq;
using System.Net;
using System.Web.Http;
using Newtonsoft.Json.Linq;
using ShopHoaQua.Helpers;
using ShopHoaQua.Services;

namespace ShopHoaQua.Controllers.Api
{
    /// <summary>
    /// Webhook SePay: khi web đã đưa lên Internet, vào my.sepay.vn → Webhooks → Thêm webhook:
    ///   URL: https://ten-mien-cua-ban/api/sepay/webhook
    ///   Kiểu chứng thực: API Key → dán đúng giá trị SePay_WebhookApiKey trong Web.config
    /// SePay gửi header "Authorization: Apikey {key}" và chờ phản hồi {"success": true}.
    /// (Trên localhost không cần webhook - web tự gọi API SePay để kiểm tra.)
    /// </summary>
    public class SePayWebhookController : ApiController
    {
        [HttpPost]
        [Route("api/sepay/webhook")]
        public IHttpActionResult Nhan([FromBody] JObject payload)
        {
            var khoa = CauHinh.SePayWebhookApiKey;
            if (khoa.Length == 0) return Content(HttpStatusCode.NotFound, new { success = false, message = "Webhook chưa được bật." });

            var auth = Request.Headers.Authorization;
            var giaTri = auth == null ? "" : (auth.Scheme + " " + auth.Parameter).Trim();
            if (!string.Equals(giaTri, "Apikey " + khoa, StringComparison.Ordinal))
                return Content(HttpStatusCode.Unauthorized, new { success = false, message = "Sai API key." });

            var gd = SePayService.DocWebhook(payload);
            if (gd == null) return Ok(new { success = true, message = "Bỏ qua giao dịch tiền ra." });

            var ketQua = SePayService.XuLyGiaoDich(gd);
            return Ok(new { success = true, message = ketQua });
        }
    }
}
