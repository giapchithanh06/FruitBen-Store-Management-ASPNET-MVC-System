using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using ShopHoaQua.Data;
using ShopHoaQua.Helpers;
using ShopHoaQua.Models;
using ShopHoaQua.Services;

namespace ShopHoaQua.Controllers
{
    public class DonHangController : Controller
    {
        private ShopHoaQuaContext db = new ShopHoaQuaContext();

        private const string SESSION_DON_VUA_DAT = "DonHangVuaDat";
        /// <summary>Danh sách đơn khách vãng lai đã tra cứu đúng (mã đơn + SĐT) trong phiên này.</summary>
        private const string SESSION_DON_DA_TRA_CUU = "DonDaTraCuu";

        private GioHang LayGioHang()
        {
            return Session[GioHangController.SESSION_KEY] as GioHang;
        }

        private bool DongBoGia(GioHang gioHang, out string loi)
        {
            loi = null;
            var dsId = gioHang.Items.Select(i => i.SanPhamId).ToList();
            var sanPhamTrongDb = db.SanPhams.Where(sp => dsId.Contains(sp.SanPhamId)).ToDictionary(sp => sp.SanPhamId);

            bool coThayDoi = false;
            foreach (var item in gioHang.Items)
            {
                SanPham sp;
                if (!sanPhamTrongDb.TryGetValue(item.SanPhamId, out sp) || !sp.ConHang || sp.SoLuongTon < item.SoLuong)
                {
                    loi = $"Rất tiếc, sản phẩm {item.TenSanPham} đã hết hoặc không đủ số lượng để giao. Vui lòng kiểm tra lại giỏ hàng.";
                    return coThayDoi;
                }
                if (item.Gia != sp.Gia)
                {
                    item.Gia = sp.Gia;
                    coThayDoi = true;
                }
                item.GiaCu = sp.DangGiamGia ? sp.GiaCu : null;
            }
            GioHangHelper.Luu(Session, gioHang);
            return coThayDoi;
        }

        private ActionResult HienFormThanhToan(DatHangViewModel model, GioHang gioHang)
        {
            ViewBag.GioHang = gioHang;
            ViewBag.TinhTien = new DonHangService(db).TinhTien(gioHang.TongTien, model.TinhThanh, model.MaGiamGia);

            var homNay = DateTime.Today;
            ViewBag.MaGoiY = db.MaGiamGias
                .Where(m => m.KichHoat
                            && (m.NgayBatDau == null || m.NgayBatDau <= homNay)
                            && (m.NgayKetThuc == null || m.NgayKetThuc >= homNay)
                            && (m.SoLuong == null || m.DaDung < m.SoLuong))
                .OrderBy(m => m.DonToiThieu).Take(4).ToList();
            return View("ThanhToan", model);
        }

        // GET: /DonHang/ThanhToan
        public ActionResult ThanhToan()
        {
            var gioHang = LayGioHang();
            if (gioHang == null || gioHang.Items.Count == 0)
            {
                TempData["ThongBaoLoi"] = "Giỏ hàng của bạn đang trống.";
                return RedirectToAction("Index", "GioHang");
            }

            string loi;
            DongBoGia(gioHang, out loi);
            if (loi != null)
            {
                TempData["ThongBaoLoi"] = loi;
                return RedirectToAction("Index", "GioHang");
            }
            var model = new DatHangViewModel();
            var taiKhoanId = PhienDangNhap.LayTaiKhoanId(Session);
            if (taiKhoanId != null)
            {
                var taiKhoan = db.TaiKhoans.Find(taiKhoanId.Value);
                if (taiKhoan != null)
                {
                    model.HoTenNguoiNhan = taiKhoan.HoTen;
                    model.Email = CauHinh.LaEmailGia(taiKhoan.Email) ? null : taiKhoan.Email;
                    model.SoDienThoai = taiKhoan.SoDienThoai;
                }

                var donGanNhat = db.DonHangs.Where(d => d.TaiKhoanId == taiKhoanId && d.TinhThanh != null)
                                            .OrderByDescending(d => d.NgayDat).FirstOrDefault();
                if (donGanNhat != null)
                {
                    model.SoDienThoai = model.SoDienThoai ?? donGanNhat.SoDienThoai;
                    model.TinhThanh = donGanNhat.TinhThanh;
                    model.PhuongXa = donGanNhat.PhuongXa;
                    model.DiaChiGiao = donGanNhat.DiaChiGiao;
                }
            }

            return HienFormThanhToan(model, gioHang);
        }

        // GET: /DonHang/TinhTien?tinh=...&ma=...
        [HttpGet]
        public JsonResult TinhTien(string tinh, string ma)
        {
            var gioHang = LayGioHang();
            if (gioHang == null || gioHang.Items.Count == 0)
                return Json(new { ok = false }, JsonRequestBehavior.AllowGet);

            var kq = new DonHangService(db).TinhTien(gioHang.TongTien, tinh, ma);
            return Json(new
            {
                ok = true,
                tamTinh = kq.TamTinh,
                phiVanChuyen = kq.PhiVanChuyen,
                chuaChonTinh = kq.ChuaChonTinh,
                giamGia = kq.GiamGia,
                tongTien = kq.TongTien,
                coNhapMa = kq.CoNhapMa,
                maHopLe = kq.MaApDung != null,
                thongBaoMa = kq.ThongBaoMa,
                conThieuMienPhiShip = kq.ConThieuMienPhiShip
            }, JsonRequestBehavior.AllowGet);
        }

        // POST: /DonHang/XacNhanDatHang
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XacNhanDatHang(DatHangViewModel model)
        {
            var gioHang = LayGioHang();
            if (gioHang == null || gioHang.Items.Count == 0)
            {
                return RedirectToAction("Index", "GioHang");
            }

            if (model.PhuongThucThanhToan != PhuongThucThanhToan.COD && model.PhuongThucThanhToan != PhuongThucThanhToan.QR)
                ModelState.AddModelError("PhuongThucThanhToan", "Vui lòng chọn phương thức thanh toán.");

            var service = new DonHangService(db);

            var maNhap = DonHangService.ChuanHoaMa(model.MaGiamGia);
            model.MaGiamGia = maNhap;
            if (maNhap.Length > 0)
            {
                var loiMa = DonHangService.KiemTraMa(service.TimMa(maNhap), gioHang.TongTien);
                if (loiMa != null) ModelState.AddModelError("MaGiamGia", loiMa);
            }

            if (!ModelState.IsValid)
            {
                return HienFormThanhToan(model, gioHang);
            }

            // 1. ĐỐI CHIẾU GIỎ HÀNG VỚI CSDL (giá có thể đã đổi, sản phẩm có thể đã hết)
            string loi;
            bool coGiaThayDoi = DongBoGia(gioHang, out loi);
            if (loi != null)
            {
                TempData["ThongBaoLoi"] = loi;
                return RedirectToAction("Index", "GioHang");
            }
            if (coGiaThayDoi)
            {
                TempData["ThongBaoLoi"] = "Giá một số sản phẩm vừa được cập nhật. Vui lòng kiểm tra lại tổng tiền rồi bấm Đặt hàng lần nữa.";
                return HienFormThanhToan(model, gioHang);
            }

            // 2. TÍNH TIỀN Ở SERVER (không lấy số tiền nào từ form)
            var tinhTien = service.TinhTien(gioHang.TongTien, model.TinhThanh, model.MaGiamGia);
            bool laQR = model.PhuongThucThanhToan == PhuongThucThanhToan.QR;

            var donHang = new DonHang
            {
                HoTenNguoiNhan = model.HoTenNguoiNhan.Trim(),
                SoDienThoai = model.SoDienThoai.Trim(),
                Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim(),
                TinhThanh = model.TinhThanh,
                PhuongXa = model.PhuongXa,
                DiaChiGiao = model.DiaChiGiao.Trim(),
                GhiChu = model.GhiChu,
                PhuongThucThanhToan = model.PhuongThucThanhToan,
                TaiKhoanId = PhienDangNhap.LayTaiKhoanId(Session), // null nếu khách vãng lai
                NgayDat = DateTime.Now,
                // QR: chờ tiền về mới trừ kho và chuyển sang "Chờ xử lý"
                TrangThai = laQR ? TrangThaiDonHang.ChoThanhToan : TrangThaiDonHang.ChoXuLy,
                DaTruKho = !laQR,
                TamTinh = tinhTien.TamTinh,
                PhiVanChuyen = tinhTien.PhiVanChuyen,
                GiamGia = tinhTien.GiamGia,
                MaGiamGiaApDung = tinhTien.MaApDung?.Ma,
                TongTien = tinhTien.TongTien,
                ChiTietDonHangs = new List<ChiTietDonHang>()
            };

            foreach (var item in gioHang.Items)
            {
                donHang.ChiTietDonHangs.Add(new ChiTietDonHang
                {
                    SanPhamId = item.SanPhamId,
                    SoLuong = item.SoLuong,
                    DonGia = item.Gia
                });
            }

            // 3. LƯU ĐƠN + TRỪ KHO (COD) + TRỪ LƯỢT MÃ TRONG CÙNG 1 TRANSACTION
            using (var giaoDich = db.Database.BeginTransaction())
            {
                try
                {
                    if (tinhTien.MaApDung != null)
                    {
                        int soDong = db.Database.ExecuteSqlCommand(
                            "UPDATE MaGiamGias SET DaDung = DaDung + 1 " +
                            "WHERE MaGiamGiaId = @p0 AND KichHoat = 1 AND (SoLuong IS NULL OR DaDung < SoLuong)",
                            tinhTien.MaApDung.MaGiamGiaId);

                        if (soDong == 0)
                        {
                            giaoDich.Rollback();
                            ModelState.AddModelError("MaGiamGia", "Mã giảm giá vừa hết lượt sử dụng.");
                            return HienFormThanhToan(model, gioHang);
                        }
                    }

                    db.DonHangs.Add(donHang);
                    db.SaveChanges(); // có DonHangId để ghi lịch sử kho

                    if (!laQR)
                    {
                        foreach (var item in gioHang.Items)
                        {
                            if (!service.TruKho(item.SanPhamId, item.SoLuong, "Bán - đơn " + donHang.MaHienThi + " (COD)", "Khách đặt hàng", donHang.DonHangId))
                            {
                                giaoDich.Rollback();
                                db.Entry(donHang).State = EntityState.Detached;
                                TempData["ThongBaoLoi"] = $"Rất tiếc, sản phẩm {item.TenSanPham} vừa hết hàng. Vui lòng kiểm tra lại giỏ hàng.";
                                return RedirectToAction("Index", "GioHang");
                            }
                        }
                    }

                    giaoDich.Commit();
                }
                catch
                {
                    giaoDich.Rollback();
                    throw;
                }
            }

            GioHangHelper.Luu(Session, new GioHang());
            Session[SESSION_DON_VUA_DAT] = donHang.DonHangId;
            ChoPhepXem(donHang.DonHangId);
            EmailService.GuiDatHang(donHang.DonHangId);

            return RedirectToAction("DatHangThanhCong", new { id = donHang.DonHangId });
        }

        // ===================== QUYỀN XEM ĐƠN =====================

        private void ChoPhepXem(int donHangId)
        {
            var ds = Session[SESSION_DON_DA_TRA_CUU] as HashSet<int> ?? new HashSet<int>();
            ds.Add(donHangId);
            Session[SESSION_DON_DA_TRA_CUU] = ds;
        }

        private bool DuocXemDon(DonHang donHang)
        {
            bool laDonVuaDat = Session[SESSION_DON_VUA_DAT] is int idVuaDat && idVuaDat == donHang.DonHangId;
            bool daTraCuu = Session[SESSION_DON_DA_TRA_CUU] is HashSet<int> ds && ds.Contains(donHang.DonHangId);
            var taiKhoanId = PhienDangNhap.LayTaiKhoanId(Session);
            bool laChuDon = taiKhoanId != null && donHang.TaiKhoanId == taiKhoanId;
            return laDonVuaDat || daTraCuu || laChuDon;
        }

        private DonHang LayDonDayDu(int id)
        {
            return db.DonHangs
                .Include(d => d.ChiTietDonHangs.Select(ct => ct.SanPham))
                .FirstOrDefault(d => d.DonHangId == id);
        }

        // GET: /DonHang/DatHangThanhCong/id
        public ActionResult DatHangThanhCong(int id)
        {
            var donHang = LayDonDayDu(id);
            if (donHang == null) return RedirectToAction("Index", "Home");

            if (!DuocXemDon(donHang))
            {
                TempData["ThongBaoLoi"] = "Bạn không có quyền xem đơn hàng này.";
                return RedirectToAction("Index", "Home");
            }

            return View(donHang);
        }

        // GET: /DonHang/TraCuu - khách không đăng nhập tra cứu đơn bằng mã đơn + số điện thoại
        public ActionResult TraCuu(string maDon)
        {
            ViewBag.MaDon = maDon;
            return View();
        }

        // POST: /DonHang/TraCuu
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult TraCuu(string maDon, string soDienThoai)
        {
            ViewBag.MaDon = maDon;
            ViewBag.SoDienThoai = soDienThoai;

            var so = (maDon ?? "").Trim().ToUpperInvariant();
            if (so.StartsWith("FB")) so = so.Substring(2);
            int id;
            var sdt = (soDienThoai ?? "").Trim().Replace(" ", "");

            if (!int.TryParse(so, out id) || sdt.Length < 9)
            {
                ViewBag.Loi = "Vui lòng nhập đúng mã đơn (vd: FB00012) và số điện thoại đặt hàng.";
                return View();
            }

            var dh = db.DonHangs.FirstOrDefault(d => d.DonHangId == id && d.SoDienThoai == sdt);
            if (dh == null)
            {
                ViewBag.Loi = "Không tìm thấy đơn hàng khớp mã đơn và số điện thoại này.";
                return View();
            }

            ChoPhepXem(dh.DonHangId);
            return RedirectToAction("ChiTiet", new { id = dh.DonHangId });
        }

        // GET: /DonHang/LichSu
        public ActionResult LichSu(string trangThai)
        {
            var taiKhoanId = PhienDangNhap.LayTaiKhoanId(Session);
            if (taiKhoanId == null)
            {
                TempData["ThongBaoLoi"] = "Vui lòng đăng nhập để xem lịch sử đơn hàng, hoặc tra cứu bằng mã đơn.";
                return RedirectToAction("TraCuu");
            }

            var query = db.DonHangs.Include(d => d.ChiTietDonHangs.Select(ct => ct.SanPham))
                                   .Where(d => d.TaiKhoanId == taiKhoanId);

            ViewBag.DemTheoTrangThai = db.DonHangs.Where(d => d.TaiKhoanId == taiKhoanId)
                .GroupBy(d => d.TrangThai)
                .Select(g => new { g.Key, Dem = g.Count() })
                .ToList()
                .ToDictionary(x => x.Key ?? "", x => x.Dem);
            ViewBag.TrangThai = trangThai;

            if (!string.IsNullOrEmpty(trangThai))
                query = query.Where(d => d.TrangThai == trangThai);

            return View(query.OrderByDescending(d => d.NgayDat).ToList());
        }

        // GET: /DonHang/ChiTiet/id
        public ActionResult ChiTiet(int id)
        {
            var donHang = LayDonDayDu(id);
            if (donHang == null || !DuocXemDon(donHang))
            {
                TempData["ThongBaoLoi"] = "Không tìm thấy đơn hàng hoặc bạn không có quyền xem đơn này.";
                return PhienDangNhap.DaDangNhap(Session) ? RedirectToAction("LichSu") : RedirectToAction("TraCuu");
            }

            // Sản phẩm khách có thể đánh giá (đơn đã hoàn thành)
            if (donHang.TrangThai == TrangThaiDonHang.HoanThanh && donHang.TaiKhoanId.HasValue)
            {
                var tk = donHang.TaiKhoanId.Value;
                ViewBag.DaDanhGia = db.DanhGias.Where(d => d.TaiKhoanId == tk).Select(d => d.SanPhamId).ToList();
            }
            return View(donHang);
        }

        // GET: /DonHang/KiemTraThanhToan/id
        // Trang QR gọi vài giây/lần: server hỏi SePay giao dịch mới rồi trả về đơn đã thanh toán chưa.
        [HttpGet]
        public async Task<JsonResult> KiemTraThanhToan(int id)
        {
            var dh = db.DonHangs.AsNoTracking().FirstOrDefault(d => d.DonHangId == id);
            if (dh == null || !DuocXemDon(dh))
                return Json(new { ok = false }, JsonRequestBehavior.AllowGet);

            if (dh.DangChoChuyenKhoan && CauHinh.CoSePay)
            {
                await SePayService.KiemTraGiaoDichMoiAsync();
                dh = db.DonHangs.AsNoTracking().First(d => d.DonHangId == id);
            }

            return Json(new
            {
                ok = true,
                daThanhToan = dh.DaThanhToan,
                trangThai = dh.TrangThai,
                tuDong = CauHinh.CoSePay
            }, JsonRequestBehavior.AllowGet);
        }

        // POST: /DonHang/HuyDon/id
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult HuyDon(int id)
        {
            var donHang = db.DonHangs.AsNoTracking().FirstOrDefault(d => d.DonHangId == id);
            if (donHang == null || !DuocXemDon(donHang))
            {
                TempData["ThongBaoLoi"] = "Không tìm thấy đơn hàng.";
                return RedirectToAction("LichSu");
            }

            if (donHang.TrangThai != TrangThaiDonHang.ChoXuLy && donHang.TrangThai != TrangThaiDonHang.ChoThanhToan)
            {
                TempData["ThongBaoLoi"] = "Đơn đã được cửa hàng xử lý nên không thể tự huỷ. Vui lòng liên hệ FruitBen để được hỗ trợ.";
                return RedirectToAction("ChiTiet", new { id });
            }

            var loi = new DonHangService(db).HuyDon(id, "Khách hàng", "Khách huỷ đơn");
            if (loi != null) TempData["ThongBaoLoi"] = loi;
            else TempData["ThongBaoThanhCong"] = $"Đã huỷ đơn {donHang.MaHienThi}."
                    + (donHang.DaThanhToan ? " FruitBen sẽ liên hệ để hoàn tiền cho bạn." : "");

            return RedirectToAction("ChiTiet", new { id });
        }

        protected override void Dispose(bool disposing)
        {
            db.Dispose();
            base.Dispose(disposing);
        }
    }
}
