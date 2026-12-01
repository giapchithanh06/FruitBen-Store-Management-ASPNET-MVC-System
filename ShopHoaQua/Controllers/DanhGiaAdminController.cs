using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using ShopHoaQua.Data;
using ShopHoaQua.Filters;

namespace ShopHoaQua.Controllers
{
    /// <summary>Kiểm duyệt đánh giá sản phẩm: ẩn/hiện hoặc xoá đánh giá không phù hợp.</summary>
    [QuyenAdmin]
    public class DanhGiaAdminController : Controller
    {
        private ShopHoaQuaContext db = new ShopHoaQuaContext();

        // GET: /DanhGiaAdmin?soSao=1&loc=an
        public ActionResult Index(int? soSao, string loc)
        {
            var query = db.DanhGias.Include(d => d.SanPham).Include(d => d.TaiKhoan).AsQueryable();
            if (soSao.HasValue) query = query.Where(d => d.SoSao == soSao.Value);
            if (loc == "an") query = query.Where(d => d.BiAn);

            ViewBag.SoSao = soSao;
            ViewBag.Loc = loc;
            ViewBag.TongSo = db.DanhGias.Count();
            ViewBag.TrungBinh = db.DanhGias.Where(d => !d.BiAn).Average(d => (double?)d.SoSao) ?? 0;
            ViewBag.TieuDeTrang = "Đánh giá";
            return View(query.OrderByDescending(d => d.NgayTao).Take(200).ToList());
        }

        // POST: /DanhGiaAdmin/AnHien/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AnHien(int id)
        {
            var dg = db.DanhGias.Find(id);
            if (dg != null)
            {
                dg.BiAn = !dg.BiAn;
                db.SaveChanges();
                TempData["ThongBao"] = dg.BiAn ? "Đã ẩn đánh giá khỏi trang sản phẩm." : "Đã hiện lại đánh giá.";
            }
            return Redirect(Request.UrlReferrer?.ToString() ?? Url.Action("Index"));
        }

        // POST: /DanhGiaAdmin/Xoa/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Xoa(int id)
        {
            var dg = db.DanhGias.Find(id);
            if (dg != null)
            {
                db.DanhGias.Remove(dg);
                db.SaveChanges();
                TempData["ThongBao"] = "Đã xoá đánh giá.";
            }
            return Redirect(Request.UrlReferrer?.ToString() ?? Url.Action("Index"));
        }

        protected override void Dispose(bool disposing)
        {
            db.Dispose();
            base.Dispose(disposing);
        }
    }
}
