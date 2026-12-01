using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using ShopHoaQua.Data;
using ShopHoaQua.Helpers;
using ShopHoaQua.Models;

namespace ShopHoaQua.Controllers
{
    public class LocSanPhamViewModel
    {
        public string Loai { get; set; }
        public string TuKhoa { get; set; }
        public decimal? GiaToiDa { get; set; }
        public string SapXep { get; set; }
        public bool GiamGia { get; set; }
        public int Trang { get; set; } = 1;

        public List<SanPham> DanhSach { get; set; } = new List<SanPham>();
        public int TongSo { get; set; }
        public int TongSoTrang { get; set; }
        public decimal GiaCaoNhat { get; set; }
        public List<string> DanhSachLoai { get; set; } = new List<string>();

        public bool DangLoc => !string.IsNullOrEmpty(Loai) || !string.IsNullOrEmpty(TuKhoa) || GiaToiDa.HasValue || GiamGia
                               || (!string.IsNullOrEmpty(SapXep) && SapXep != "macdinh");

        public static readonly Dictionary<string, string> CACH_SAP_XEP = new Dictionary<string, string>
        {
            { "macdinh", "Mặc định" },
            { "moinhat", "Mới nhất" },
            { "banchay", "Bán chạy" },
            { "giatang", "Giá thấp đến cao" },
            { "giagiam", "Giá cao đến thấp" },
            { "giamnhieu", "Giảm giá nhiều" }
        };
    }

    public class SanPhamController : Controller
    {
        private ShopHoaQuaContext db = new ShopHoaQuaContext();
        private const int SO_SAN_PHAM_MOI_TRANG = 9;

        // GET: /SanPham
        public ActionResult Index(LocSanPhamViewModel loc)
        {
            loc = loc ?? new LocSanPhamViewModel();
            if (loc.Trang < 1) loc.Trang = 1; 
            loc.TuKhoa = (loc.TuKhoa ?? "").Trim();

            var dangBan = db.SanPhams.Where(sp => sp.ConHang);
            loc.DanhSachLoai = dangBan.Select(sp => sp.Loai).Distinct().OrderBy(l => l).ToList();
            loc.GiaCaoNhat = dangBan.Select(sp => (decimal?)sp.Gia).Max() ?? 0;

            IQueryable<SanPham> query = dangBan;

            if (!string.IsNullOrEmpty(loc.Loai))
            {
                string loaiChuan = loc.Loai.Trim().ToLower();
                query = query.Where(sp => sp.Loai.Trim().ToLower() == loaiChuan);
            }

            if (loc.TuKhoa.Length > 0)
            {
                var k = loc.TuKhoa;
                query = query.Where(sp => sp.TenSanPham.Contains(k) || sp.Loai.Contains(k) || sp.MoTa.Contains(k));
            }

            if (loc.GiaToiDa.HasValue && loc.GiaToiDa.Value < loc.GiaCaoNhat)
            {
                var max = loc.GiaToiDa.Value;
                query = query.Where(sp => sp.Gia <= max);
            }
            else
            {
                loc.GiaToiDa = null; 
            }

            if (loc.GiamGia)
                query = query.Where(sp => sp.GiaCu != null && sp.GiaCu > sp.Gia);

            switch (loc.SapXep)
            {
                case "moinhat": query = query.OrderByDescending(sp => sp.NgayTao).ThenByDescending(sp => sp.SanPhamId); break;
                case "giatang": query = query.OrderBy(sp => sp.Gia); break;
                case "giagiam": query = query.OrderByDescending(sp => sp.Gia); break;
                case "giamnhieu": query = query.OrderByDescending(sp => sp.GiaCu != null && sp.GiaCu > sp.Gia ? (sp.GiaCu - sp.Gia) / sp.GiaCu : 0); break;
                case "banchay":
                    query = query.OrderByDescending(sp => db.ChiTietDonHangs
                                    .Where(ct => ct.SanPhamId == sp.SanPhamId && ct.DonHang.TrangThai != TrangThaiDonHang.DaHuy)
                                    .Sum(ct => (int?)ct.SoLuong) ?? 0)
                                 .ThenBy(sp => sp.SanPhamId);
                    break;
                default:
                    query = loc.TuKhoa.Length > 0
                        ? query.OrderByDescending(sp => sp.TenSanPham.Contains(loc.TuKhoa)).ThenBy(sp => sp.SanPhamId)
                        : query.OrderBy(sp => sp.SanPhamId);
                    break;
            }

            loc.TongSo = query.Count();
            loc.TongSoTrang = (int)Math.Ceiling(loc.TongSo / (double)SO_SAN_PHAM_MOI_TRANG);
            if (loc.TongSoTrang > 0 && loc.Trang > loc.TongSoTrang) loc.Trang = loc.TongSoTrang;

            loc.DanhSach = query.Skip((loc.Trang - 1) * SO_SAN_PHAM_MOI_TRANG).Take(SO_SAN_PHAM_MOI_TRANG).ToList();
            if (!loc.DangLoc && loc.Trang == 1)
            {
                ViewBag.HangMoi = dangBan.OrderByDescending(sp => sp.NgayTao).ThenByDescending(sp => sp.SanPhamId).Take(10).ToList();
                ViewBag.DangGiam = dangBan.Where(sp => sp.GiaCu != null && sp.GiaCu > sp.Gia)
                                         .OrderByDescending(sp => (sp.GiaCu - sp.Gia) / sp.GiaCu).Take(6).ToList();
            }

            ViewBag.TieuDeTrang = loc.TuKhoa.Length > 0 ? "Tìm kiếm: " + loc.TuKhoa : (loc.Loai ?? "Cửa hàng");
            return View(loc);
        }

        // GET: /SanPham/ChiTiet/id
        public ActionResult ChiTiet(int id)
        {
            var sp = db.SanPhams.Include(x => x.HinhAnhPhu).FirstOrDefault(x => x.SanPhamId == id);
            if (sp == null) return RedirectToAction("Trang404", "Home");
            ViewBag.SanPhamLienQuan = db.SanPhams
                .Where(x => x.Loai == sp.Loai && x.SanPhamId != sp.SanPhamId && x.ConHang)
                .OrderByDescending(x => x.GiaCu != null && x.GiaCu > x.Gia)
                .ThenBy(x => Guid.NewGuid())
                .Take(4).ToList();

            ViewBag.DaBan = db.ChiTietDonHangs
                .Where(ct => ct.SanPhamId == id && ct.DonHang.TrangThai != TrangThaiDonHang.DaHuy)
                .Sum(ct => (int?)ct.SoLuong) ?? 0;

            // ----- Đánh giá -----
            var danhGia = db.DanhGias.Include(d => d.TaiKhoan)
                .Where(d => d.SanPhamId == id && !d.BiAn)
                .OrderByDescending(d => d.NgayTao).ToList();
            ViewBag.DanhGia = danhGia;

            var taiKhoanId = PhienDangNhap.LayTaiKhoanId(Session);
            if (taiKhoanId != null)
            {
                var tk = taiKhoanId.Value;
                ViewBag.DaYeuThich = db.YeuThichs.Any(y => y.TaiKhoanId == tk && y.SanPhamId == id);
                ViewBag.DuocDanhGia = DaMuaVaNhanHang(tk, id);
                ViewBag.DanhGiaCuaToi = db.DanhGias.FirstOrDefault(d => d.TaiKhoanId == tk && d.SanPhamId == id);
            }

            // ----- Sản phẩm vừa xem (lưu id trong cookie, tối đa 8) -----
            var vuaXem = DocVuaXem().Where(x => x != id).ToList();
            ViewBag.VuaXem = vuaXem.Any()
                ? db.SanPhams.Where(x => vuaXem.Contains(x.SanPhamId) && x.ConHang).ToList()
                    .OrderBy(x => vuaXem.IndexOf(x.SanPhamId)).Take(4).ToList()
                : new List<SanPham>();
            GhiVuaXem(new[] { id }.Concat(vuaXem).Take(8));

            // ----- Chia sẻ Facebook/Zalo (Open Graph) -----
            ViewBag.MoTaTrang = string.IsNullOrWhiteSpace(sp.MoTa)
                ? $"{sp.TenSanPham} - {sp.Gia:#,##0}đ/kg tại FruitBen"
                : (sp.MoTa.Length > 160 ? sp.MoTa.Substring(0, 157) + "..." : sp.MoTa);
            ViewBag.AnhChiaSe = "~/assets/img/products/" + sp.HinhAnh;

            ViewBag.TieuDeTrang = sp.TenSanPham;
            return View(sp);
        }

        private bool DaMuaVaNhanHang(int taiKhoanId, int sanPhamId)
        {
            return db.ChiTietDonHangs.Any(ct => ct.SanPhamId == sanPhamId
                                                && ct.DonHang.TaiKhoanId == taiKhoanId
                                                && ct.DonHang.TrangThai == TrangThaiDonHang.HoanThanh);
        }

        private const string COOKIE_VUA_XEM = "FruitBen.VuaXem";

        private List<int> DocVuaXem()
        {
            var c = Request.Cookies[COOKIE_VUA_XEM];
            if (c == null || string.IsNullOrEmpty(c.Value)) return new List<int>();
            return c.Value.Split('.').Select(s => { int v; return int.TryParse(s, out v) ? v : 0; })
                    .Where(v => v > 0).Distinct().ToList();
        }

        private void GhiVuaXem(IEnumerable<int> ds)
        {
            Response.Cookies.Add(new HttpCookie(COOKIE_VUA_XEM, string.Join(".", ds))
            {
                Expires = DateTime.Now.AddDays(30),
                HttpOnly = true
            });
        }

        // POST: /SanPham/DanhGia - chỉ khách đã nhận hàng mới gửi được, gửi lại thì cập nhật đánh giá cũ
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ValidateInput(false)] // cho phép gõ "<3", nội dung luôn được mã hoá HTML khi hiển thị nên vẫn an toàn
        public ActionResult DanhGia(int sanPhamId, int soSao, string noiDung)
        {
            var sp = db.SanPhams.Find(sanPhamId);
            if (sp == null) return HttpNotFound();
            var quayLai = Url.SanPham(sp.SanPhamId, sp.TenSanPham) + "#danh-gia";

            var taiKhoanId = PhienDangNhap.LayTaiKhoanId(Session);
            if (taiKhoanId == null)
            {
                TempData["ThongBaoLoi"] = "Vui lòng đăng nhập để đánh giá sản phẩm.";
                return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = quayLai });
            }
            if (!DaMuaVaNhanHang(taiKhoanId.Value, sanPhamId))
            {
                TempData["ThongBaoLoi"] = "Bạn chỉ có thể đánh giá sản phẩm đã mua và nhận hàng thành công.";
                return Redirect(quayLai);
            }
            if (soSao < 1 || soSao > 5)
            {
                TempData["ThongBaoLoi"] = "Vui lòng chọn số sao từ 1 đến 5.";
                return Redirect(quayLai);
            }

            noiDung = (noiDung ?? "").Trim();
            if (noiDung.Length > 1000) noiDung = noiDung.Substring(0, 1000);

            var tk = taiKhoanId.Value;
            var dg = db.DanhGias.FirstOrDefault(d => d.TaiKhoanId == tk && d.SanPhamId == sanPhamId);
            if (dg == null)
            {
                db.DanhGias.Add(new Models.DanhGia { SanPhamId = sanPhamId, TaiKhoanId = tk, SoSao = soSao, NoiDung = noiDung, NgayTao = DateTime.Now });
                TempData["ThongBaoThanhCong"] = "Cảm ơn bạn đã đánh giá sản phẩm!";
            }
            else
            {
                dg.SoSao = soSao;
                dg.NoiDung = noiDung;
                dg.NgayTao = DateTime.Now;
                TempData["ThongBaoThanhCong"] = "Đã cập nhật đánh giá của bạn.";
            }
            db.SaveChanges();
            return Redirect(quayLai);
        }

        // GET: /SanPham/GoiY?q=dau - gợi ý khi gõ ô tìm kiếm
        [HttpGet]
        public JsonResult GoiY(string q)
        {
            q = (q ?? "").Trim();
            if (q.Length < 1) return Json(new object[0], JsonRequestBehavior.AllowGet);

            var ds = db.SanPhams
                .Where(sp => sp.ConHang && (sp.TenSanPham.Contains(q) || sp.Loai.Contains(q)))
                .OrderByDescending(sp => sp.TenSanPham.StartsWith(q))
                .ThenBy(sp => sp.TenSanPham)
                .Take(6).ToList()
                .Select(sp => new
                {
                    ten = sp.TenSanPham,
                    gia = sp.Gia,
                    giaCu = sp.DangGiamGia ? sp.GiaCu : null,
                    het = sp.SoLuongTon <= 0,
                    anh = Url.Content("~/assets/img/products/" + sp.HinhAnh),
                    url = Url.SanPham(sp.SanPhamId, sp.TenSanPham)
                });
            return Json(ds, JsonRequestBehavior.AllowGet);
        }

        // GET: /SanPham/TimKiem?tuKhoa=dâu  
        public ActionResult TimKiem(string tuKhoa)
        {
            return RedirectToAction("Index", new { tuKhoa });
        }

        protected override void Dispose(bool disposing)
        {
            db.Dispose();
            base.Dispose(disposing);
        }
    }
}
