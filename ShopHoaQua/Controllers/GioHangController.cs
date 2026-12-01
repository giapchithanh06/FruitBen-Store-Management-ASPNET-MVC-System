using ShopHoaQua.Data;
using ShopHoaQua.Helpers;
using ShopHoaQua.Models;
using System.Linq;
using System.Web.Mvc;

namespace ShopHoaQua.Controllers
{
    public class GioHangController : Controller
    {
        private ShopHoaQuaContext db = new ShopHoaQuaContext();

        public const string SESSION_KEY = GioHangHelper.SESSION_KEY;

        private GioHang LayGioHang() => GioHangHelper.Lay(Session);

        private void Luu(GioHang gio) => GioHangHelper.Luu(Session, gio);

        private ActionResult QuayLaiTrangTruoc()
        {
            return Redirect(Request.UrlReferrer?.ToString() ?? Url.Action("Index", "SanPham"));
        }

        /// <summary>Thêm vào giỏ bằng AJAX: trả JSON để trang không phải tải lại.</summary>
        private ActionResult KetQua(bool ok, string thongBao, GioHang gio)
        {
            if (Request.IsAjaxRequest())
                return Json(new { ok, thongBao, soLuong = gio.TongSoLuong, tongTien = gio.TongTien, urlGioHang = Url.Action("Index") });

            TempData[ok ? "ThongBaoThanhCong" : "ThongBaoLoi"] = thongBao;
            if (ok) TempData["HienNutGioHang"] = true;
            return QuayLaiTrangTruoc();
        }

        // GET: /GioHang
        public ActionResult Index()
        {
            return View(LayGioHang());
        }

        // GET: /GioHang/Mini - dữ liệu giỏ hàng thu gọn cho menu trên header
        [HttpGet]
        public JsonResult Mini()
        {
            var gio = LayGioHang();
            return Json(new
            {
                soLuong = gio.TongSoLuong,
                tongTien = gio.TongTien,
                items = gio.Items.Select(i => new
                {
                    ten = i.TenSanPham,
                    soLuong = i.SoLuong,
                    thanhTien = i.ThanhTien,
                    anh = Url.Content("~/assets/img/products/" + i.HinhAnh),
                    url = Url.SanPham(i.SanPhamId, i.TenSanPham)
                })
            }, JsonRequestBehavior.AllowGet);
        }

        // POST: /GioHang/ThemVaoGio
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemVaoGio(int sanPhamId, int soLuong = 1, bool muaNgay = false)
        {
            var gioHang = LayGioHang();
            if (soLuong < 1) return KetQua(false, "Số lượng phải lớn hơn 0.", gioHang);

            var sp = db.SanPhams.Find(sanPhamId);
            if (sp == null || !sp.ConHang)
                return KetQua(false, "Sản phẩm không tồn tại hoặc đã ngừng kinh doanh.", gioHang);

            var itemTrongGio = gioHang.Items.FirstOrDefault(i => i.SanPhamId == sanPhamId);
            int soLuongDaCo = itemTrongGio != null ? itemTrongGio.SoLuong : 0;
            int tongSoLuongYeuCau = soLuong + soLuongDaCo;
            if (sp.SoLuongTon < tongSoLuongYeuCau)
            {
                return KetQua(false, $"Rất tiếc, {sp.TenSanPham} chỉ còn {sp.SoLuongTon} kg trong kho" +
                                     (soLuongDaCo > 0 ? $" (giỏ hàng của bạn đã có {soLuongDaCo})." : "."), gioHang);
            }

            gioHang.ThemSanPham(sp, soLuong);
            Luu(gioHang);

            if (muaNgay) return RedirectToAction("ThanhToan", "DonHang");

            return KetQua(true, $"Đã thêm {soLuong} kg {sp.TenSanPham} vào giỏ hàng!", gioHang);
        }

        // POST: /GioHang/CapNhat
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CapNhat(int sanPhamId, int soLuong)
        {
            var gioHang = LayGioHang();

            if (soLuong > 0)
            {
                var sp = db.SanPhams.Find(sanPhamId);
                if (sp == null || !sp.ConHang || sp.SoLuongTon == 0)
                {
                    gioHang.XoaSanPham(sanPhamId);
                    Luu(gioHang);
                    TempData["ThongBaoLoi"] = "Sản phẩm đã hết hàng hoặc ngừng kinh doanh nên đã được xoá khỏi giỏ.";
                    return RedirectToAction("Index");
                }

                if (soLuong > sp.SoLuongTon)
                {
                    TempData["ThongBaoLoi"] = $"{sp.TenSanPham} chỉ còn {sp.SoLuongTon} kg, số lượng đã được điều chỉnh về {sp.SoLuongTon}.";
                    soLuong = sp.SoLuongTon;
                }
            }
            gioHang.CapNhatSoLuong(sanPhamId, soLuong);
            Luu(gioHang);
            return RedirectToAction("Index");
        }

        // POST: /GioHang/Xoa
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Xoa(int sanPhamId)
        {
            var gioHang = LayGioHang();
            gioHang.XoaSanPham(sanPhamId);
            Luu(gioHang);
            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing)
        {
            db.Dispose();
            base.Dispose(disposing);
        }
    }
}
