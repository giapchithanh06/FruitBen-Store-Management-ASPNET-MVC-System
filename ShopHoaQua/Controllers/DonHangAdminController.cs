using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using ShopHoaQua.Data;
using ShopHoaQua.Filters;
using ShopHoaQua.Helpers;
using ShopHoaQua.Models;
using ShopHoaQua.Services;

namespace ShopHoaQua.Controllers
{
    public class LocDonHangViewModel
    {
        public string TrangThai { get; set; }
        public string TuKhoa { get; set; }
        public int? TaiKhoanId { get; set; }
        public int Trang { get; set; } = 1;
        public DateTime? TuNgay { get; set; }
        public DateTime? DenNgay { get; set; }

        public List<DonHang> DanhSach { get; set; } = new List<DonHang>();
        public Dictionary<string, int> DemTheoTrangThai { get; set; } = new Dictionary<string, int>();
        public int TongSo { get; set; }
        public int TongSoTrang { get; set; }
        public string TenKhachHang { get; set; }
    }

    [QuyenAdmin]
    public class DonHangAdminController : Controller
    {
        private ShopHoaQuaContext db = new ShopHoaQuaContext();
        private const int SO_DON_MOI_TRANG = 15;

        // GET: /DonHangAdmin?trangThai=Chờ xử lý&tuKhoa=0901&trang=1
        public ActionResult Index(LocDonHangViewModel loc)
        {
            loc = loc ?? new LocDonHangViewModel();
            if (loc.Trang < 1) loc.Trang = 1;
            var query = LocCoBan(loc);

            loc.DemTheoTrangThai = query.GroupBy(d => d.TrangThai)
                .Select(g => new { g.Key, Dem = g.Count() }).ToList()
                .ToDictionary(x => x.Key ?? "", x => x.Dem);

            if (!string.IsNullOrEmpty(loc.TrangThai))
                query = query.Where(d => d.TrangThai == loc.TrangThai);

            loc.TongSo = query.Count();
            loc.TongSoTrang = (int)Math.Ceiling(loc.TongSo / (double)SO_DON_MOI_TRANG);
            if (loc.TongSoTrang > 0 && loc.Trang > loc.TongSoTrang) loc.Trang = loc.TongSoTrang;

            loc.DanhSach = query.Include(d => d.ChiTietDonHangs)
                .OrderByDescending(d => d.NgayDat)
                .Skip((loc.Trang - 1) * SO_DON_MOI_TRANG).Take(SO_DON_MOI_TRANG)
                .ToList();

            ViewBag.TieuDeTrang = "Đơn hàng";
            return View(loc);
        }

        /// <summary>Lọc theo khách hàng + từ khoá (mã đơn, tên, SĐT) + khoảng ngày - dùng chung cho danh sách và xuất CSV.</summary>
        private IQueryable<DonHang> LocCoBan(LocDonHangViewModel loc)
        {
            loc.TuKhoa = (loc.TuKhoa ?? "").Trim();
            IQueryable<DonHang> query = db.DonHangs;

            if (loc.TaiKhoanId.HasValue)
            {
                var id = loc.TaiKhoanId.Value;
                query = query.Where(d => d.TaiKhoanId == id);
                loc.TenKhachHang = db.TaiKhoans.Where(t => t.TaiKhoanId == id).Select(t => t.HoTen).FirstOrDefault();
            }

            if (loc.TuKhoa.Length > 0)
            {
                var k = loc.TuKhoa;
                int maDon;
                var soTrongMa = k.StartsWith("FB", StringComparison.OrdinalIgnoreCase) ? k.Substring(2) : k;
                bool laMa = int.TryParse(soTrongMa, out maDon);
                query = query.Where(d => (laMa && d.DonHangId == maDon) || d.HoTenNguoiNhan.Contains(k) || d.SoDienThoai.Contains(k));
            }

            if (loc.TuNgay.HasValue)
            {
                var tu = loc.TuNgay.Value.Date;
                query = query.Where(d => d.NgayDat >= tu);
            }
            if (loc.DenNgay.HasValue)
            {
                var den = loc.DenNgay.Value.Date.AddDays(1);
                query = query.Where(d => d.NgayDat < den);
            }
            return query;
        }

        // GET: /DonHangAdmin/XuatCsv?... (cùng bộ lọc với danh sách) - mở được bằng Excel
        public ActionResult XuatCsv(LocDonHangViewModel loc)
        {
            loc = loc ?? new LocDonHangViewModel();
            var query = LocCoBan(loc);
            if (!string.IsNullOrEmpty(loc.TrangThai)) query = query.Where(d => d.TrangThai == loc.TrangThai);

            var ds = query.Include(d => d.ChiTietDonHangs.Select(c => c.SanPham)).OrderByDescending(d => d.NgayDat).ToList();
            var csv = new CsvHelper("Mã đơn", "Ngày đặt", "Khách hàng", "Điện thoại", "Email", "Địa chỉ", "Sản phẩm",
                                    "Tạm tính", "Phí ship", "Giảm giá", "Mã giảm giá", "Tổng tiền", "Thanh toán", "Đã thanh toán", "Trạng thái");
            foreach (var d in ds)
            {
                csv.Dong(d.MaHienThi, d.NgayDat.ToString("dd/MM/yyyy HH:mm"), d.HoTenNguoiNhan, d.SoDienThoai, d.Email, d.DiaChiDayDu,
                         string.Join("; ", d.ChiTietDonHangs.Select(c => (c.SanPham?.TenSanPham ?? "#" + c.SanPhamId) + " x" + c.SoLuong + "kg")),
                         d.TamTinh, d.PhiVanChuyen, d.GiamGia, d.MaGiamGiaApDung, d.TongTien,
                         d.TenPhuongThucThanhToan, d.DaThanhToan ? "Có" : "Chưa", d.TrangThai);
            }
            return File(csv.ToBytes(), "text/csv", $"don-hang-{DateTime.Now:yyyyMMdd-HHmm}.csv");
        }

        // GET: /DonHangAdmin/InPhieu/5 - phiếu giao hàng / hoá đơn để in
        public ActionResult InPhieu(int id)
        {
            var dh = db.DonHangs.Include(d => d.ChiTietDonHangs.Select(ct => ct.SanPham)).FirstOrDefault(d => d.DonHangId == id);
            if (dh == null) return HttpNotFound();
            return View(dh);
        }

        // GET: /DonHangAdmin/ChiTiet/id
        public ActionResult ChiTiet(int id)
        {
            var dh = db.DonHangs.Include(d => d.ChiTietDonHangs.Select(ct => ct.SanPham)).FirstOrDefault(d => d.DonHangId == id);
            if (dh == null) return HttpNotFound();

            if (dh.TaiKhoanId.HasValue)
            {
                ViewBag.TaiKhoan = db.TaiKhoans.Find(dh.TaiKhoanId.Value);
                ViewBag.SoDonCuaKhach = db.DonHangs.Count(d => d.TaiKhoanId == dh.TaiKhoanId);
            }
            ViewBag.TrangThaiTiepTheo = DonHangService.TrangThaiTiepTheo(dh.TrangThai);
            ViewBag.TieuDeTrang = "Đơn " + dh.MaHienThi;
            return View(dh);
        }

        // POST: /DonHangAdmin/DoiTrangThai
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DoiTrangThai(int id, string trangThaiMoi, string quayVe)
        {
            var loi = new DonHangService(db).DoiTrangThai(id, trangThaiMoi, Session["HoTen"] as string ?? "Quản trị viên");
            if (loi != null)
            {
                TempData["ThongBaoLoi"] = loi;
            }
            else
            {
                TempData["ThongBao"] = trangThaiMoi == TrangThaiDonHang.DaHuy
                    ? $"Đã huỷ đơn FB{id:D5}, tồn kho và lượt mã giảm giá đã được hoàn lại."
                    : $"Đơn FB{id:D5} chuyển sang \"{trangThaiMoi}\".";
            }

            if (Url.IsLocalUrl(quayVe)) return Redirect(quayVe);
            return RedirectToAction("ChiTiet", new { id });
        }

        // POST: /DonHangAdmin/DaThanhToan/id
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DaThanhToan(int id)
        {
            // Dùng chung logic với SePay: đánh dấu đã trả tiền + trừ tồn kho (nếu đơn QR chưa trừ)
            var kq = new DonHangService(db).XacNhanThanhToan(id, "ADMIN-" + DateTime.Now.ToString("yyyyMMddHHmmss"),
                                                             Session["HoTen"] as string ?? "Quản trị viên");
            if (!kq.ThanhCong) TempData["ThongBaoLoi"] = kq.ThongBao;
            else if (kq.ThieuHang) TempData["ThongBaoLoi"] = kq.ThongBao;
            else TempData["ThongBao"] = $"Đơn FB{id:D5}: {kq.ThongBao}";
            return RedirectToAction("ChiTiet", new { id });
        }

        protected override void Dispose(bool disposing)
        {
            db.Dispose();
            base.Dispose(disposing);
        }
    }
}
