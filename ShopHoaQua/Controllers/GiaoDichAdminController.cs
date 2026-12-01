using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using ShopHoaQua.Data;
using ShopHoaQua.Filters;
using ShopHoaQua.Helpers;
using ShopHoaQua.Services;

namespace ShopHoaQua.Controllers
{
    /// <summary>Đối soát chuyển khoản: các giao dịch tiền vào nhận từ SePay và kết quả khớp đơn.</summary>
    [QuyenAdmin]
    public class GiaoDichAdminController : Controller
    {
        private ShopHoaQuaContext db = new ShopHoaQuaContext();

        // GET: /GiaoDichAdmin
        public ActionResult Index()
        {
            ViewBag.CoSePay = CauHinh.CoSePay;
            ViewBag.LoiGanNhat = SePayService.LoiGanNhat;
            ViewBag.LanKiemTraCuoi = SePayService.LanKiemTraCuoi;
            ViewBag.TieuDeTrang = "Giao dịch ngân hàng";
            return View(db.GiaoDichNganHangs.OrderByDescending(g => g.NgayNhan).Take(200).ToList());
        }

        // POST: /GiaoDichAdmin/KiemTraNgay - hỏi SePay ngay lập tức
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> KiemTraNgay()
        {
            if (!CauHinh.CoSePay)
            {
                TempData["ThongBaoLoi"] = "Chưa cấu hình SePay_ApiToken trong Web.config.";
                return RedirectToAction("Index");
            }
            int truoc = db.GiaoDichNganHangs.Count();
            await SePayService.KiemTraGiaoDichMoiAsync(boQuaGianCach: true);
            int moi = db.GiaoDichNganHangs.Count() - truoc;

            if (SePayService.LoiGanNhat != null) TempData["ThongBaoLoi"] = "SePay báo lỗi: " + SePayService.LoiGanNhat;
            else TempData["ThongBao"] = moi > 0 ? $"Đã nhận {moi} giao dịch mới." : "Không có giao dịch mới.";
            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing)
        {
            db.Dispose();
            base.Dispose(disposing);
        }
    }
}
