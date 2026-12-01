using System.Web.Mvc;
using System.Web.Routing;

namespace ShopHoaQua
{
    public class RouteConfig
    {
        public static void RegisterRoutes(RouteCollection routes)
        {
            routes.IgnoreRoute("{resource}.axd/{*pathInfo}");

            // Chương 1.2.3 Routing trong ASP.NET MVC
            // Link thân thiện SEO: /san-pham/12/dau-tay-da-lat (phần tên không bắt buộc, link cũ /san-pham/12 vẫn chạy)
            routes.MapRoute(
                name: "SanPhamChiTiet",
                url: "san-pham/{id}/{slug}",
                defaults: new { controller = "SanPham", action = "ChiTiet", slug = UrlParameter.Optional },
                constraints: new { id = @"\d+" }
            );

            routes.MapRoute(
                name: "Default",
                url: "{controller}/{action}/{id}",
                defaults: new { controller = "Home", action = "Index", id = UrlParameter.Optional }
            );
        }
    }
}
