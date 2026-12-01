using System;
using System.Data.Entity;
using System.Diagnostics;
using System.Net;
using System.Threading;
using System.Web;
using System.Web.Http;
using System.Web.Mvc;
using System.Web.Routing;
using System.Web.SessionState;
using ShopHoaQua.Data;
using ShopHoaQua.Helpers;
using ShopHoaQua.Services;

namespace ShopHoaQua
{
    public class MvcApplication : System.Web.HttpApplication
    {
        /// <summary>Luồng nền chạy mỗi phút: hỏi SePay giao dịch mới + huỷ đơn QR quá hạn.</summary>
        private static Timer _boHenGio;
        private static int _dangChay;

        protected void Application_Start()
        {
            // Google, SePay, Gemini đều bắt buộc HTTPS với TLS 1.2 trở lên
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            Database.SetInitializer<ShopHoaQuaContext>(null);
            CapNhatCSDL.ChayNeuCan(); // tự thêm bảng/cột mới, không cần chạy script SQL bằng tay

            AreaRegistration.RegisterAllAreas();
            GlobalConfiguration.Configure(WebApiConfig.Register);
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);

            _boHenGio = new Timer(_ => ViecDinhKy(), null, TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(1));
        }

        private static void ViecDinhKy()
        {
            if (Interlocked.Exchange(ref _dangChay, 1) == 1) return; // lần trước chưa xong thì bỏ qua
            try
            {
                // Hỏi SePay trước rồi mới huỷ đơn quá hạn, để đơn vừa chuyển khoản sát giờ không bị huỷ nhầm
                SePayService.KiemTraGiaoDichMoiAsync(boQuaGianCach: true).GetAwaiter().GetResult();
                using (var db = new ShopHoaQuaContext())
                {
                    new DonHangService(db).HuyDonQuaHan();
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError("ViecDinhKy: " + ex);
            }
            finally
            {
                Interlocked.Exchange(ref _dangChay, 0);
            }
        }

        protected void Application_End()
        {
            _boHenGio?.Dispose();
        }

        protected void Application_BeginRequest()
        {
            // Nhớ địa chỉ web để chèn link vào email gửi từ luồng nền
            if (CauHinh.UrlTuRequest == null && Request.Url != null)
                CauHinh.UrlTuRequest = Request.Url.GetLeftPart(UriPartial.Authority) + Request.ApplicationPath.TrimEnd('/');
        }

        protected void Application_PostAuthorizeRequest()
        {
            var path = HttpContext.Current.Request.AppRelativeCurrentExecutionFilePath;
            if (path != null && path.StartsWith("~/api", StringComparison.OrdinalIgnoreCase))
            {
                HttpContext.Current.SetSessionStateBehavior(SessionStateBehavior.Required);
            }
        }

        protected void Application_Error()
        {
            var loi = Server.GetLastError() as HttpException;
            if (loi == null || loi.GetHttpCode() != 404) return;

            var path = Request.AppRelativeCurrentExecutionFilePath ?? "";
            if (path.StartsWith("~/Home/Trang404", StringComparison.OrdinalIgnoreCase)) return;

            Server.ClearError();
            Response.Redirect("~/Home/Trang404");
        }
    }
}
