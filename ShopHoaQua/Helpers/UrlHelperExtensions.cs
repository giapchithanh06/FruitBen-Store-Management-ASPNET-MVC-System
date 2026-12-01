using System.Web.Mvc;

namespace ShopHoaQua.Helpers
{
    public static class UrlHelperExtensions
    {
        /// <summary>
        /// Link sản phẩm thân thiện SEO: /san-pham/12/dau-tay-da-lat
        /// (link cũ /san-pham/12 và /SanPham/ChiTiet/12 vẫn chạy bình thường).
        /// </summary>
        public static string SanPham(this UrlHelper url, int id, string ten)
        {
            return url.RouteUrl("SanPhamChiTiet", new { id, slug = UploadAnhHelper.TaoSlug(ten) });
        }

        /// <summary>Đường dẫn tuyệt đối (http://...) - dùng cho thẻ Open Graph khi chia sẻ Facebook/Zalo.</summary>
        public static string TuyetDoi(this UrlHelper url, string duongDan)
        {
            var req = url.RequestContext.HttpContext.Request;
            return req.Url.GetLeftPart(System.UriPartial.Authority) + url.Content(duongDan);
        }
    }
}
