using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using ShopHoaQua.Data;
using ShopHoaQua.Filters;
using ShopHoaQua.Helpers;
using ShopHoaQua.Models;

namespace ShopHoaQua.Controllers
{
    public class DoanhThuNgay
    {
        public DateTime Ngay { get; set; }
        public string Nhan { get; set; }
        public string NhanPhu { get; set; }
        public decimal Tien { get; set; }
        public int SoDon { get; set; }
    }

    public class SanPhamBanChay
    {
        public SanPham SanPham { get; set; }
        public int SoLuong { get; set; }
        public decimal DoanhThu { get; set; }
    }

    public class TongQuanViewModel
    {
        // Khoảng thời gian đang xem
        public DateTime TuNgay { get; set; }
        public DateTime DenNgay { get; set; }

        /// <summary>Doanh thu thực: chỉ đơn "Hoàn thành" (đã giao, đã thu tiền).</summary>
        public decimal DoanhThuThuc { get; set; }
        /// <summary>Doanh thu dự kiến: đơn đã chốt chưa huỷ (Chờ xử lý + Đang giao + Hoàn thành).</summary>
        public decimal DoanhThuDuKien { get; set; }
        public decimal DaThuTien { get; set; }
        public int SoDonTrongKy { get; set; }
        public int SoDonHuyTrongKy { get; set; }
        public decimal GiaTriTrungBinh { get; set; }

        public int SoDon { get; set; }
        public int SoDonChoThanhToan { get; set; }
        public int SoDonChoXuLy { get; set; }
        public int SoDonDangGiao { get; set; }
        public int SoDonCanHoanTien { get; set; }
        public int SoSanPhamDangBan { get; set; }
        public int SoSapHetHang { get; set; }
        public int SoKhachHang { get; set; }
        public int SoKhachMoiTrongKy { get; set; }
        public int SoLienHeChuaXuLy { get; set; }
        public List<DoanhThuNgay> BieuDo { get; set; }
        public bool BieuDoTheoThang { get; set; }
        public List<SanPhamBanChay> BanChay { get; set; }
        public List<SanPham> SapHetHang { get; set; }
        public List<DonHang> DonMoi { get; set; }
        public List<TaiKhoan> KhachMoi { get; set; }
    }

    [QuyenAdmin]
    public class QuanTriController : Controller
    {
        public const int NGUONG_SAP_HET_HANG = 10;

        private ShopHoaQuaContext db = new ShopHoaQuaContext();

        private static readonly string[] TrangThaiDaChot = { TrangThaiDonHang.ChoXuLy, TrangThaiDonHang.DangGiao, TrangThaiDonHang.HoanThanh };

        private static void ChuanHoaKhoang(ref DateTime? tuNgay, ref DateTime? denNgay)
        {
            var homNay = DateTime.Today;
            if (!denNgay.HasValue || denNgay > homNay) denNgay = homNay;
            if (!tuNgay.HasValue) tuNgay = new DateTime(homNay.Year, homNay.Month, 1);
            if (tuNgay > denNgay) tuNgay = denNgay;
            if ((denNgay.Value - tuNgay.Value).TotalDays > 366) tuNgay = denNgay.Value.AddDays(-366);
            tuNgay = tuNgay.Value.Date;
            denNgay = denNgay.Value.Date;
        }

        // GET: /QuanTri?tuNgay=2026-11-01&denNgay=2026-11-30
        public ActionResult Index(DateTime? tuNgay, DateTime? denNgay)
        {
            ChuanHoaKhoang(ref tuNgay, ref denNgay);
            var tu = tuNgay.Value;
            var denCuoi = denNgay.Value.AddDays(1);

            var trongKy = db.DonHangs.Where(d => d.NgayDat >= tu && d.NgayDat < denCuoi);
            var daChot = trongKy.Where(d => TrangThaiDaChot.Contains(d.TrangThai));

            // ----- Biểu đồ: theo ngày nếu ≤ 45 ngày, theo tháng nếu dài hơn -----
            bool theoThang = (denNgay.Value - tu).TotalDays > 45;
            var theoNgay = daChot.GroupBy(d => DbFunctions.TruncateTime(d.NgayDat))
                .Select(g => new { Ngay = g.Key, Tien = g.Sum(d => d.TongTien), SoDon = g.Count() })
                .ToList();
            var thu = new[] { "CN", "T2", "T3", "T4", "T5", "T6", "T7" };
            List<DoanhThuNgay> bieuDo;
            if (!theoThang)
            {
                bieuDo = Enumerable.Range(0, (int)(denNgay.Value - tu).TotalDays + 1).Select(i =>
                {
                    var ngay = tu.AddDays(i);
                    var dong = theoNgay.FirstOrDefault(x => x.Ngay == ngay);
                    return new DoanhThuNgay { Ngay = ngay, Nhan = thu[(int)ngay.DayOfWeek], NhanPhu = ngay.ToString("dd/MM"), Tien = dong?.Tien ?? 0, SoDon = dong?.SoDon ?? 0 };
                }).ToList();
            }
            else
            {
                var dauThang = new DateTime(tu.Year, tu.Month, 1);
                bieuDo = new List<DoanhThuNgay>();
                for (var m = dauThang; m <= denNgay.Value; m = m.AddMonths(1))
                {
                    var cuoi = m.AddMonths(1);
                    var trong = theoNgay.Where(x => x.Ngay >= m && x.Ngay < cuoi).ToList();
                    bieuDo.Add(new DoanhThuNgay { Ngay = m, Nhan = "T" + m.Month, NhanPhu = m.ToString("yyyy"), Tien = trong.Sum(x => x.Tien), SoDon = trong.Sum(x => x.SoDon) });
                }
            }

            // ----- Bán chạy trong kỳ -----
            var banChayRaw = db.ChiTietDonHangs
                .Where(ct => ct.DonHang.NgayDat >= tu && ct.DonHang.NgayDat < denCuoi && TrangThaiDaChot.Contains(ct.DonHang.TrangThai))
                .GroupBy(ct => ct.SanPhamId)
                .Select(g => new { SanPhamId = g.Key, SoLuong = g.Sum(ct => ct.SoLuong), DoanhThu = g.Sum(ct => ct.SoLuong * ct.DonGia) })
                .OrderByDescending(x => x.SoLuong)
                .Take(5).ToList();
            var idBanChay = banChayRaw.Select(x => x.SanPhamId).ToList();
            var spBanChay = db.SanPhams.Where(sp => idBanChay.Contains(sp.SanPhamId)).ToDictionary(sp => sp.SanPhamId);

            int soDonChot = daChot.Count();
            decimal duKien = daChot.Sum(d => (decimal?)d.TongTien) ?? 0;

            var model = new TongQuanViewModel
            {
                TuNgay = tu,
                DenNgay = denNgay.Value,
                DoanhThuThuc = trongKy.Where(d => d.TrangThai == TrangThaiDonHang.HoanThanh).Sum(d => (decimal?)d.TongTien) ?? 0,
                DoanhThuDuKien = duKien,
                DaThuTien = daChot.Where(d => d.DaThanhToan).Sum(d => (decimal?)d.TongTien) ?? 0,
                SoDonTrongKy = trongKy.Count(),
                SoDonHuyTrongKy = trongKy.Count(d => d.TrangThai == TrangThaiDonHang.DaHuy),
                GiaTriTrungBinh = soDonChot > 0 ? Math.Round(duKien / soDonChot) : 0,

                SoDon = db.DonHangs.Count(),
                SoDonChoThanhToan = db.DonHangs.Count(d => d.TrangThai == TrangThaiDonHang.ChoThanhToan),
                SoDonChoXuLy = db.DonHangs.Count(d => d.TrangThai == TrangThaiDonHang.ChoXuLy),
                SoDonDangGiao = db.DonHangs.Count(d => d.TrangThai == TrangThaiDonHang.DangGiao),
                SoDonCanHoanTien = db.DonHangs.Count(d => d.GhiChuHeThong != null && d.GhiChuHeThong.Contains("hoàn tiền") && d.TrangThai != TrangThaiDonHang.DaHuy),
                SoSanPhamDangBan = db.SanPhams.Count(sp => sp.ConHang),
                SoSapHetHang = db.SanPhams.Count(sp => sp.ConHang && sp.SoLuongTon <= NGUONG_SAP_HET_HANG),
                SoKhachHang = db.TaiKhoans.Count(t => t.VaiTro != "Admin"),
                SoKhachMoiTrongKy = db.TaiKhoans.Count(t => t.VaiTro != "Admin" && t.NgayDangKy >= tu && t.NgayDangKy < denCuoi),
                SoLienHeChuaXuLy = db.LienHes.Count(l => !l.DaXuLy),
                BieuDo = bieuDo,
                BieuDoTheoThang = theoThang,
                BanChay = banChayRaw.Where(x => spBanChay.ContainsKey(x.SanPhamId))
                    .Select(x => new SanPhamBanChay { SanPham = spBanChay[x.SanPhamId], SoLuong = x.SoLuong, DoanhThu = x.DoanhThu })
                    .ToList(),
                SapHetHang = db.SanPhams.Where(sp => sp.ConHang && sp.SoLuongTon <= NGUONG_SAP_HET_HANG)
                    .OrderBy(sp => sp.SoLuongTon).Take(6).ToList(),
                DonMoi = db.DonHangs.OrderByDescending(d => d.NgayDat).Take(6).ToList(),
                KhachMoi = db.TaiKhoans.Where(t => t.VaiTro != "Admin").OrderByDescending(t => t.NgayDangKy).Take(5).ToList()
            };

            ViewBag.TieuDeTrang = "Tổng quan";
            return View(model);
        }

        // GET: /QuanTri/XuatBaoCao?tuNgay=...&denNgay=... - báo cáo doanh thu theo ngày + theo sản phẩm (mở bằng Excel)
        public ActionResult XuatBaoCao(DateTime? tuNgay, DateTime? denNgay)
        {
            ChuanHoaKhoang(ref tuNgay, ref denNgay);
            var tu = tuNgay.Value;
            var denCuoi = denNgay.Value.AddDays(1);

            var don = db.DonHangs.Where(d => d.NgayDat >= tu && d.NgayDat < denCuoi).ToList();
            var csv = new CsvHelper($"BÁO CÁO DOANH THU FRUITBEN {tu:dd/MM/yyyy} - {denNgay:dd/MM/yyyy}");
            csv.Dong();
            csv.Dong("Ngày", "Số đơn", "Đơn huỷ", "Doanh thu dự kiến", "Doanh thu thực (hoàn thành)", "Đã thu tiền");
            for (var ngay = tu; ngay < denCuoi; ngay = ngay.AddDays(1))
            {
                var trong = don.Where(d => d.NgayDat.Date == ngay).ToList();
                var chot = trong.Where(d => TrangThaiDaChot.Contains(d.TrangThai)).ToList();
                csv.Dong(ngay.ToString("dd/MM/yyyy"), trong.Count, trong.Count(d => d.TrangThai == TrangThaiDonHang.DaHuy),
                         chot.Sum(d => d.TongTien), trong.Where(d => d.TrangThai == TrangThaiDonHang.HoanThanh).Sum(d => d.TongTien),
                         chot.Where(d => d.DaThanhToan).Sum(d => d.TongTien));
            }
            var tatCaChot = don.Where(d => TrangThaiDaChot.Contains(d.TrangThai)).ToList();
            csv.Dong("TỔNG", don.Count, don.Count(d => d.TrangThai == TrangThaiDonHang.DaHuy), tatCaChot.Sum(d => d.TongTien),
                     don.Where(d => d.TrangThai == TrangThaiDonHang.HoanThanh).Sum(d => d.TongTien), tatCaChot.Where(d => d.DaThanhToan).Sum(d => d.TongTien));

            csv.Dong();
            csv.Dong("Sản phẩm", "Loại", "Số kg bán", "Doanh thu");
            var theoSp = db.ChiTietDonHangs.Include(ct => ct.SanPham)
                .Where(ct => ct.DonHang.NgayDat >= tu && ct.DonHang.NgayDat < denCuoi && TrangThaiDaChot.Contains(ct.DonHang.TrangThai))
                .ToList()
                .GroupBy(ct => ct.SanPhamId)
                .Select(g => new { Sp = g.First().SanPham, SoLuong = g.Sum(x => x.SoLuong), Tien = g.Sum(x => x.ThanhTien) })
                .OrderByDescending(x => x.Tien);
            foreach (var x in theoSp)
                csv.Dong(x.Sp?.TenSanPham, x.Sp?.Loai, x.SoLuong, x.Tien);

            return File(csv.ToBytes(), "text/csv", $"bao-cao-doanh-thu-{tu:yyyyMMdd}-{denNgay:yyyyMMdd}.csv");
        }

        [ChildActionOnly]
        public ActionResult DemDonChoXuLy()
        {
            var so = db.DonHangs.Count(d => d.TrangThai == TrangThaiDonHang.ChoXuLy);
            return Content(so > 0 ? so.ToString() : "");
        }

        protected override void Dispose(bool disposing)
        {
            db.Dispose();
            base.Dispose(disposing);
        }
    }
}
