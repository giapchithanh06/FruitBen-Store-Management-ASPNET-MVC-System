using System;
using System.Linq;
using System.Web.Mvc;
using ShopHoaQua.Data;
using ShopHoaQua.Filters;

namespace ShopHoaQua.Controllers
{
    /// <summary>Hộp thư liên hệ: xem tin nhắn khách gửi từ trang Liên hệ, đánh dấu đã xử lý, xoá.</summary>
    [QuyenAdmin]
    public class LienHeAdminController : Controller
    {
        private ShopHoaQuaContext db = new ShopHoaQuaContext();
        private const int SO_MOI_TRANG = 20;

        // GET: /LienHeAdmin?loc=chua|da&tuKhoa=...&trang=1
        public ActionResult Index(string loc, string tuKhoa, int trang = 1)
        {
            tuKhoa = (tuKhoa ?? "").Trim();
            var query = db.LienHes.AsQueryable();
            if (tuKhoa.Length > 0)
                query = query.Where(l => l.HoTen.Contains(tuKhoa) || l.Email.Contains(tuKhoa) || l.SoDienThoai.Contains(tuKhoa)
                                         || l.ChuDe.Contains(tuKhoa) || l.TinNhan.Contains(tuKhoa));

            ViewBag.SoChuaXuLy = db.LienHes.Count(l => !l.DaXuLy);
            ViewBag.SoDaXuLy = db.LienHes.Count(l => l.DaXuLy);

            if (loc == "chua") query = query.Where(l => !l.DaXuLy);
            else if (loc == "da") query = query.Where(l => l.DaXuLy);

            int tongSo = query.Count();
            int tongTrang = Math.Max(1, (int)Math.Ceiling(tongSo / (double)SO_MOI_TRANG));
            trang = Math.Max(1, Math.Min(trang, tongTrang));

            ViewBag.Loc = loc;
            ViewBag.TuKhoa = tuKhoa;
            ViewBag.Trang = trang;
            ViewBag.TongTrang = tongTrang;
            ViewBag.TongSo = tongSo;
            ViewBag.TieuDeTrang = "Liên hệ";

            return View(query.OrderBy(l => l.DaXuLy).ThenByDescending(l => l.NgayGui)
                             .Skip((trang - 1) * SO_MOI_TRANG).Take(SO_MOI_TRANG).ToList());
        }

        // POST: /LienHeAdmin/DanhDau/5 - bật/tắt "đã xử lý"
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DanhDau(int id, string quayVe)
        {
            var lh = db.LienHes.Find(id);
            if (lh != null)
            {
                lh.DaXuLy = !lh.DaXuLy;
                lh.NgayXuLy = lh.DaXuLy ? DateTime.Now : (DateTime?)null;
                db.SaveChanges();
                TempData["ThongBao"] = lh.DaXuLy ? $"Đã đánh dấu liên hệ của {lh.HoTen} là đã xử lý." : $"Đã chuyển liên hệ của {lh.HoTen} về chưa xử lý.";
            }
            return Url.IsLocalUrl(quayVe) ? (ActionResult)Redirect(quayVe) : RedirectToAction("Index");
        }

        // POST: /LienHeAdmin/Xoa/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Xoa(int id, string quayVe)
        {
            var lh = db.LienHes.Find(id);
            if (lh != null)
            {
                db.LienHes.Remove(lh);
                db.SaveChanges();
                TempData["ThongBao"] = "Đã xoá liên hệ.";
            }
            return Url.IsLocalUrl(quayVe) ? (ActionResult)Redirect(quayVe) : RedirectToAction("Index");
        }

        [ChildActionOnly]
        public ActionResult DemChuaXuLy()
        {
            var so = db.LienHes.Count(l => !l.DaXuLy);
            return Content(so > 0 ? so.ToString() : "");
        }

        protected override void Dispose(bool disposing)
        {
            db.Dispose();
            base.Dispose(disposing);
        }
    }
}
