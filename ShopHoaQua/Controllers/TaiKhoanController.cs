using System;
using System.Data.Entity;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using ShopHoaQua.Data;
using ShopHoaQua.Helpers;
using ShopHoaQua.Models;
using ShopHoaQua.Services;

namespace ShopHoaQua.Controllers
{
    public class TaiKhoanController : Controller
    {
        private ShopHoaQuaContext db = new ShopHoaQuaContext();

        private const string SESSION_GOOGLE_STATE = "GoogleState";
        private const string SESSION_GOOGLE_RETURN = "GoogleReturnUrl";
        private const int SO_GIO_HIEU_LUC_LINK_DAT_LAI = 1;

        private int? TaiKhoanId => PhienDangNhap.LayTaiKhoanId(Session);

        private ActionResult VeTrangSauDangNhap(TaiKhoan taiKhoan, string returnUrl)
        {
            if (Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
            if (taiKhoan.VaiTro == PhienDangNhap.VAI_TRO_ADMIN) return RedirectToAction("Index", "QuanTri");
            return RedirectToAction("Index", "Home");
        }

        private ActionResult YeuCauDangNhap(string tuTrang)
        {
            TempData["ThongBaoLoi"] = "Vui lòng đăng nhập để tiếp tục.";
            return RedirectToAction("DangNhap", new { returnUrl = tuTrang });
        }

        // ===================== ĐĂNG NHẬP =====================

        // GET: /TaiKhoan/DangNhap
        public ActionResult DangNhap(string returnUrl)
        {
            if (PhienDangNhap.DaDangNhap(Session))
                return PhienDangNhap.LaAdmin(Session) ? RedirectToAction("Index", "QuanTri") : RedirectToAction("Index", "Home");

            ViewBag.ReturnUrl = returnUrl;
            return View(new DangNhapViewModel());
        }

        // POST: /TaiKhoan/DangNhap
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DangNhap(DangNhapViewModel model, string returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            if (!ModelState.IsValid) return View(model);

            int phutKhoa = GioiHanDangNhap.ConKhoa(model.Email);
            if (phutKhoa > 0)
            {
                ModelState.AddModelError("", $"Bạn đã nhập sai quá {GioiHanDangNhap.SO_LAN_TOI_DA} lần. Vui lòng thử lại sau {phutKhoa} phút hoặc dùng \"Quên mật khẩu\".");
                return View(model);
            }

            var taiKhoan = db.TaiKhoans.FirstOrDefault(t => t.Email == model.Email);

            if (taiKhoan == null || !MatKhauHelper.KiemTra(model.MatKhau, taiKhoan.MatKhau))
            {
                int conLai = GioiHanDangNhap.GhiSai(model.Email);
                ModelState.AddModelError("", conLai > 0
                    ? $"Email hoặc mật khẩu không đúng. Còn {conLai} lần thử."
                    : $"Bạn đã nhập sai quá nhiều lần, tài khoản tạm khoá đăng nhập {GioiHanDangNhap.SO_PHUT_KHOA} phút.");
                return View(model);
            }
            GioiHanDangNhap.XoaDem(model.Email);

            if (!MatKhauHelper.DaDuocBam(taiKhoan.MatKhau))
            {
                taiKhoan.MatKhau = MatKhauHelper.BamMatKhau(model.MatKhau);
                db.SaveChanges();
            }

            PhienDangNhap.GhiSession(Session, taiKhoan);
            if (model.GhiNho) PhienDangNhap.GhiCookieGhiNho(Response, taiKhoan);

            TempData["ThongBaoThanhCong"] = "Xin chào " + taiKhoan.HoTen + ", chúc bạn mua sắm vui vẻ!";
            return VeTrangSauDangNhap(taiKhoan, returnUrl);
        }

        // ===================== ĐĂNG NHẬP GOOGLE =====================

        private string GoogleRedirectUri()
        {
            var cauHinh = CauHinh.Doc("Google_RedirectUri");
            if (cauHinh.Length > 0) return cauHinh;
            return Request.Url.GetLeftPart(UriPartial.Authority) + Url.Action("GoogleCallback");
        }

        // GET: /TaiKhoan/DangNhapGoogle
        public ActionResult DangNhapGoogle(string returnUrl)
        {
            if (!CauHinh.CoGoogle)
            {
                TempData["ThongBaoLoi"] = "Đăng nhập Google chưa được cấu hình (Google_ClientId / Google_ClientSecret trong Web.config).";
                return RedirectToAction("DangNhap", new { returnUrl });
            }

            var state = TaoMaNgauNhien(24);
            Session[SESSION_GOOGLE_STATE] = state;
            Session[SESSION_GOOGLE_RETURN] = returnUrl;
            return Redirect(GoogleAuthHelper.TaoLinkDangNhap(GoogleRedirectUri(), state));
        }

        // GET: /TaiKhoan/GoogleCallback?code=...&state=...
        public async Task<ActionResult> GoogleCallback(string code, string state, string error)
        {
            var returnUrl = Session[SESSION_GOOGLE_RETURN] as string;
            var stateDung = Session[SESSION_GOOGLE_STATE] as string;
            Session.Remove(SESSION_GOOGLE_STATE);

            if (!string.IsNullOrEmpty(error))
            {
                TempData["ThongBaoLoi"] = "Bạn đã huỷ đăng nhập bằng Google.";
                return RedirectToAction("DangNhap", new { returnUrl });
            }
            if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(stateDung) || state != stateDung)
            {
                TempData["ThongBaoLoi"] = "Phiên đăng nhập Google không hợp lệ, vui lòng thử lại.";
                return RedirectToAction("DangNhap", new { returnUrl });
            }

            ThongTinGoogle g;
            try
            {
                g = await GoogleAuthHelper.LayThongTinAsync(code, GoogleRedirectUri());
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Google login: " + ex.Message);
                TempData["ThongBaoLoi"] = "Không đăng nhập được bằng Google. Vui lòng thử lại.";
                return RedirectToAction("DangNhap", new { returnUrl });
            }

            if (string.IsNullOrEmpty(g.Email) || !g.EmailDaXacMinh)
            {
                TempData["ThongBaoLoi"] = "Tài khoản Google chưa xác minh email nên không dùng được.";
                return RedirectToAction("DangNhap", new { returnUrl });
            }

            // Tìm theo GoogleId, sau đó theo email (liên kết với tài khoản đã đăng ký bằng email trước đó)
            var taiKhoan = db.TaiKhoans.FirstOrDefault(t => t.GoogleId == g.Id)
                           ?? db.TaiKhoans.FirstOrDefault(t => t.Email == g.Email);
            bool moi = false;
            if (taiKhoan == null)
            {
                moi = true;
                taiKhoan = new TaiKhoan
                {
                    HoTen = string.IsNullOrWhiteSpace(g.HoTen) ? g.Email.Split('@')[0] : (g.HoTen.Length > 100 ? g.HoTen.Substring(0, 100) : g.HoTen),
                    Email = g.Email,
                    // Không dùng mật khẩu: lưu 1 mật khẩu ngẫu nhiên đã băm (khách có thể tự đặt mật khẩu trong trang tài khoản)
                    MatKhau = MatKhauHelper.BamMatKhau(TaoMaNgauNhien(32)),
                    VaiTro = PhienDangNhap.VAI_TRO_KHACH_HANG,
                    NgayDangKy = DateTime.Now
                };
                db.TaiKhoans.Add(taiKhoan);
            }
            taiKhoan.GoogleId = g.Id;
            if (!string.IsNullOrEmpty(g.Anh) && g.Anh.Length <= 500) taiKhoan.AnhDaiDien = g.Anh;
            db.SaveChanges();

            PhienDangNhap.GhiSession(Session, taiKhoan);
            PhienDangNhap.GhiCookieGhiNho(Response, taiKhoan);

            TempData["ThongBaoThanhCong"] = moi
                ? "Chào mừng " + taiKhoan.HoTen + "! Tài khoản FruitBen đã được tạo bằng Google."
                : "Xin chào " + taiKhoan.HoTen + ", chúc bạn mua sắm vui vẻ!";
            return VeTrangSauDangNhap(taiKhoan, returnUrl);
        }

        // ===================== ĐĂNG NHẬP FACEBOOK =====================
        // Facebook ở chế độ Live chỉ chấp nhận địa chỉ quay về https, nên callback chạy ở cổng SSL
        // https://localhost:44300 (cùng web, cùng Session vì cookie gắn theo "localhost", không theo cổng).
        // Đăng nhập xong thì chuyển khách về đúng địa chỉ http ban đầu.

        private const string SESSION_FB_STATE = "FacebookState";
        private const string SESSION_FB_RETURN = "FacebookReturnUrl";
        private const string SESSION_FB_GOC = "FacebookDiaChiGoc";

        // GET: /TaiKhoan/DangNhapFacebook
        public ActionResult DangNhapFacebook(string returnUrl)
        {
            if (!CauHinh.CoFacebook)
            {
                TempData["ThongBaoLoi"] = "Đăng nhập Facebook chưa được cấu hình (Facebook_AppId / Facebook_AppSecret).";
                return RedirectToAction("DangNhap", new { returnUrl });
            }

            var state = TaoMaNgauNhien(24);
            Session[SESSION_FB_STATE] = state;
            Session[SESSION_FB_RETURN] = returnUrl;
            Session[SESSION_FB_GOC] = Request.Url.GetLeftPart(UriPartial.Authority);
            return Redirect(FacebookAuthHelper.TaoLinkDangNhap(CauHinh.FacebookRedirectUri, state));
        }

        // GET: /TaiKhoan/FacebookCallback?code=...&state=...
        public async Task<ActionResult> FacebookCallback(string code, string state, string error)
        {
            var returnUrl = Session[SESSION_FB_RETURN] as string;
            var stateDung = Session[SESSION_FB_STATE] as string;
            var goc = Session[SESSION_FB_GOC] as string ?? "";
            Session.Remove(SESSION_FB_STATE);

            // Quay về đúng địa chỉ (http) mà khách đã bấm nút Facebook
            Func<string, ActionResult> veTrang = duongDan => Redirect(goc + duongDan);
            Func<string, ActionResult> baoLoi = loi =>
            {
                TempData["ThongBaoLoi"] = loi;
                return veTrang(Url.Action("DangNhap", new { returnUrl }));
            };

            if (!string.IsNullOrEmpty(error)) return baoLoi("Bạn đã huỷ đăng nhập bằng Facebook.");
            if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(stateDung) || state != stateDung)
                return baoLoi("Phiên đăng nhập Facebook không hợp lệ, vui lòng thử lại.");

            ThongTinFacebook f;
            try
            {
                f = await FacebookAuthHelper.LayThongTinAsync(code, CauHinh.FacebookRedirectUri);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Facebook login: " + ex.Message);
                return baoLoi("Không đăng nhập được bằng Facebook. Vui lòng thử lại.");
            }
            if (string.IsNullOrEmpty(f.Id)) return baoLoi("Facebook không trả về thông tin tài khoản.");

            // Facebook chỉ trả email đã xác nhận -> được phép liên kết với tài khoản cùng email.
            // Tài khoản Facebook đăng ký bằng số điện thoại không có email -> tạo email giả để vẫn đăng nhập được.
            var coEmail = !string.IsNullOrWhiteSpace(f.Email);
            var taiKhoan = db.TaiKhoans.FirstOrDefault(t => t.FacebookId == f.Id)
                           ?? (coEmail ? db.TaiKhoans.FirstOrDefault(t => t.Email == f.Email) : null);
            bool moi = false;
            if (taiKhoan == null)
            {
                moi = true;
                var ten = string.IsNullOrWhiteSpace(f.HoTen) ? "Khách Facebook" : f.HoTen.Trim();
                taiKhoan = new TaiKhoan
                {
                    HoTen = ten.Length > 100 ? ten.Substring(0, 100) : ten,
                    Email = coEmail ? f.Email : "fb." + f.Id + CauHinh.DUOI_EMAIL_FACEBOOK,
                    MatKhau = MatKhauHelper.BamMatKhau(TaoMaNgauNhien(32)),
                    VaiTro = PhienDangNhap.VAI_TRO_KHACH_HANG,
                    NgayDangKy = DateTime.Now
                };
                db.TaiKhoans.Add(taiKhoan);
            }
            taiKhoan.FacebookId = f.Id;
            if (!string.IsNullOrEmpty(f.Anh) && f.Anh.Length <= 500) taiKhoan.AnhDaiDien = f.Anh;
            db.SaveChanges();

            PhienDangNhap.GhiSession(Session, taiKhoan);
            PhienDangNhap.GhiCookieGhiNho(Response, taiKhoan);

            TempData["ThongBaoThanhCong"] = moi
                ? "Chào mừng " + taiKhoan.HoTen + "! Tài khoản FruitBen đã được tạo bằng Facebook."
                : "Xin chào " + taiKhoan.HoTen + ", chúc bạn mua sắm vui vẻ!";

            if (Url.IsLocalUrl(returnUrl)) return veTrang(returnUrl);
            return veTrang(taiKhoan.VaiTro == PhienDangNhap.VAI_TRO_ADMIN ? Url.Action("Index", "QuanTri") : Url.Action("Index", "Home"));
        }

        // ===================== ĐĂNG KÝ / ĐĂNG XUẤT =====================

        // GET: /TaiKhoan/DangKy
        public ActionResult DangKy()
        {
            return View(new DangKyViewModel());
        }

        // POST: /TaiKhoan/DangKy
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DangKy(DangKyViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            if (db.TaiKhoans.Any(t => t.Email == model.Email))
            {
                ModelState.AddModelError("Email", "Email này đã được đăng ký.");
                return View(model);
            }

            var taiKhoan = new TaiKhoan
            {
                HoTen = model.HoTen.Trim(),
                Email = model.Email.Trim(),
                SoDienThoai = string.IsNullOrWhiteSpace(model.SoDienThoai) ? null : model.SoDienThoai.Trim(),
                MatKhau = MatKhauHelper.BamMatKhau(model.MatKhau), // chỉ lưu bản băm
                VaiTro = PhienDangNhap.VAI_TRO_KHACH_HANG
            };

            db.TaiKhoans.Add(taiKhoan);
            db.SaveChanges();

            TempData["ThongBao"] = "Đăng ký thành công! Vui lòng đăng nhập.";
            return RedirectToAction("DangNhap");
        }

        // GET: /TaiKhoan/DangXuat
        public ActionResult DangXuat()
        {
            Session.Clear();
            Session.Abandon();
            PhienDangNhap.XoaCookieGhiNho(Response);

            return RedirectToAction("DangNhap");
        }

        // ===================== TÀI KHOẢN CỦA TÔI =====================

        // GET: /TaiKhoan/ThongTin
        public ActionResult ThongTin()
        {
            if (TaiKhoanId == null) return YeuCauDangNhap(Url.Action("ThongTin"));
            var tk = db.TaiKhoans.Find(TaiKhoanId.Value);
            if (tk == null) return DangXuat();
            return View(TaoThongTin(tk));
        }

        private ThongTinTaiKhoanViewModel TaoThongTin(TaiKhoan tk)
        {
            var id = tk.TaiKhoanId;
            return new ThongTinTaiKhoanViewModel
            {
                HoTen = tk.HoTen,
                Email = tk.Email,
                SoDienThoai = tk.SoDienThoai,
                LaTaiKhoanGoogle = !string.IsNullOrEmpty(tk.GoogleId),
                LaTaiKhoanFacebook = !string.IsNullOrEmpty(tk.FacebookId),
                ChuaCoEmail = CauHinh.LaEmailGia(tk.Email),
                AnhDaiDien = tk.AnhDaiDien,
                NgayDangKy = tk.NgayDangKy,
                SoDon = db.DonHangs.Count(d => d.TaiKhoanId == id),
                TongChiTieu = db.DonHangs.Where(d => d.TaiKhoanId == id && d.TrangThai == TrangThaiDonHang.HoanThanh)
                                         .Sum(d => (decimal?)d.TongTien) ?? 0,
                SoYeuThich = db.YeuThichs.Count(y => y.TaiKhoanId == id)
            };
        }

        // POST: /TaiKhoan/ThongTin
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThongTin(ThongTinTaiKhoanViewModel model)
        {
            if (TaiKhoanId == null) return YeuCauDangNhap(Url.Action("ThongTin"));
            var tk = db.TaiKhoans.Find(TaiKhoanId.Value);
            if (tk == null) return DangXuat();

            if (!ModelState.IsValid)
            {
                var day = TaoThongTin(tk);
                day.HoTen = model.HoTen;
                day.SoDienThoai = model.SoDienThoai;
                return View(day);
            }

            tk.HoTen = model.HoTen.Trim();
            tk.SoDienThoai = string.IsNullOrWhiteSpace(model.SoDienThoai) ? null : model.SoDienThoai.Trim();
            db.SaveChanges();
            Session[PhienDangNhap.KEY_HO_TEN] = tk.HoTen;

            TempData["ThongBaoThanhCong"] = "Đã cập nhật thông tin tài khoản.";
            return RedirectToAction("ThongTin");
        }

        // GET: /TaiKhoan/DoiMatKhau
        public ActionResult DoiMatKhau()
        {
            if (TaiKhoanId == null) return YeuCauDangNhap(Url.Action("DoiMatKhau"));
            var tk = db.TaiKhoans.Find(TaiKhoanId.Value);
            ViewBag.LaGoogle = tk != null && (!string.IsNullOrEmpty(tk.GoogleId) || !string.IsNullOrEmpty(tk.FacebookId));
            return View(new DoiMatKhauViewModel());
        }

        // POST: /TaiKhoan/DoiMatKhau
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DoiMatKhau(DoiMatKhauViewModel model)
        {
            if (TaiKhoanId == null) return YeuCauDangNhap(Url.Action("DoiMatKhau"));
            var tk = db.TaiKhoans.Find(TaiKhoanId.Value);
            if (tk == null) return DangXuat();
            // Tài khoản đăng nhập bằng Google/Facebook không có mật khẩu do khách đặt -> không cần nhập mật khẩu cũ
            bool laGoogle = !string.IsNullOrEmpty(tk.GoogleId) || !string.IsNullOrEmpty(tk.FacebookId);
            ViewBag.LaGoogle = laGoogle;

            if (!laGoogle && !MatKhauHelper.KiemTra(model.MatKhauCu, tk.MatKhau))
                ModelState.AddModelError("MatKhauCu", "Mật khẩu hiện tại không đúng.");

            if (!ModelState.IsValid) return View(model);

            tk.MatKhau = MatKhauHelper.BamMatKhau(model.MatKhauMoi);
            db.SaveChanges();

            // Đổi mật khẩu làm cookie "ghi nhớ" cũ hết hiệu lực trên mọi máy -> cấp cookie mới cho máy này
            if (Request.Cookies[PhienDangNhap.COOKIE_GHI_NHO] != null) PhienDangNhap.GhiCookieGhiNho(Response, tk);

            TempData["ThongBaoThanhCong"] = "Đổi mật khẩu thành công.";
            return RedirectToAction("ThongTin");
        }

        // ===================== QUÊN MẬT KHẨU =====================

        // GET: /TaiKhoan/QuenMatKhau
        public ActionResult QuenMatKhau()
        {
            return View(new QuenMatKhauViewModel());
        }

        // POST: /TaiKhoan/QuenMatKhau
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult QuenMatKhau(QuenMatKhauViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var tk = db.TaiKhoans.FirstOrDefault(t => t.Email == model.Email);
            if (tk != null)
            {
                tk.MaDatLaiMatKhau = TaoMaNgauNhien(32);
                tk.HanDatLaiMatKhau = DateTime.Now.AddHours(SO_GIO_HIEU_LUC_LINK_DAT_LAI);
                db.SaveChanges();

                var link = Request.Url.GetLeftPart(UriPartial.Authority) + Url.Action("DatLaiMatKhau", new { ma = tk.MaDatLaiMatKhau });

                if (CauHinh.CoEmail)
                {
                    EmailService.Gui(tk.Email, "FruitBen - Đặt lại mật khẩu",
                        $"<p>Xin chào <b>{HttpUtility.HtmlEncode(tk.HoTen)}</b>,</p>" +
                        $"<p>Bấm nút bên dưới để đặt mật khẩu mới. Link có hiệu lực {SO_GIO_HIEU_LUC_LINK_DAT_LAI} giờ.</p>" +
                        $"<p><a href='{link}' style='background:#F28123;color:#fff;padding:10px 18px;border-radius:8px;text-decoration:none'>Đặt lại mật khẩu</a></p>" +
                        "<p style='color:#888'>Nếu bạn không yêu cầu, hãy bỏ qua email này.</p>");
                }
                else if (Request.IsLocal)
                {
                    // Chạy trên máy cá nhân mà chưa cấu hình SMTP: hiện link luôn để demo được
                    ViewBag.LinkDemo = link;
                }
            }

            // Luôn báo giống nhau để người lạ không dò được email nào đã đăng ký
            ViewBag.DaGui = true;
            return View(model);
        }

        // GET: /TaiKhoan/DatLaiMatKhau?ma=...
        public ActionResult DatLaiMatKhau(string ma)
        {
            if (TimTheoMaDatLai(ma) == null)
            {
                TempData["ThongBaoLoi"] = "Link đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.";
                return RedirectToAction("QuenMatKhau");
            }
            return View(new DatLaiMatKhauViewModel { Ma = ma });
        }

        // POST: /TaiKhoan/DatLaiMatKhau
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DatLaiMatKhau(DatLaiMatKhauViewModel model)
        {
            var tk = TimTheoMaDatLai(model.Ma);
            if (tk == null)
            {
                TempData["ThongBaoLoi"] = "Link đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.";
                return RedirectToAction("QuenMatKhau");
            }
            if (!ModelState.IsValid) return View(model);

            tk.MatKhau = MatKhauHelper.BamMatKhau(model.MatKhauMoi);
            tk.MaDatLaiMatKhau = null;
            tk.HanDatLaiMatKhau = null;
            db.SaveChanges();
            GioiHanDangNhap.XoaDem(tk.Email);

            TempData["ThongBao"] = "Đặt lại mật khẩu thành công! Vui lòng đăng nhập bằng mật khẩu mới.";
            return RedirectToAction("DangNhap");
        }

        private TaiKhoan TimTheoMaDatLai(string ma)
        {
            if (string.IsNullOrWhiteSpace(ma) || ma.Length < 20) return null;
            var tk = db.TaiKhoans.FirstOrDefault(t => t.MaDatLaiMatKhau == ma);
            if (tk == null || tk.HanDatLaiMatKhau == null || tk.HanDatLaiMatKhau < DateTime.Now) return null;
            return tk;
        }

        // ===================== YÊU THÍCH =====================

        // GET: /TaiKhoan/YeuThich
        public ActionResult YeuThich()
        {
            if (TaiKhoanId == null) return YeuCauDangNhap(Url.Action("YeuThich"));
            var id = TaiKhoanId.Value;
            var ds = db.YeuThichs.Include(y => y.SanPham)
                       .Where(y => y.TaiKhoanId == id)
                       .OrderByDescending(y => y.NgayTao)
                       .Select(y => y.SanPham).ToList();
            return View(ds);
        }

        // POST: /TaiKhoan/BatTatYeuThich (AJAX hoặc form thường)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult BatTatYeuThich(int sanPhamId)
        {
            if (TaiKhoanId == null)
            {
                if (Request.IsAjaxRequest())
                    return Json(new { ok = false, canDangNhap = true, url = Url.Action("DangNhap", new { returnUrl = Request.UrlReferrer?.PathAndQuery }) });
                return YeuCauDangNhap(Request.UrlReferrer?.PathAndQuery);
            }

            var id = TaiKhoanId.Value;
            var co = db.YeuThichs.FirstOrDefault(y => y.TaiKhoanId == id && y.SanPhamId == sanPhamId);
            bool daThich;
            if (co != null)
            {
                db.YeuThichs.Remove(co);
                daThich = false;
            }
            else
            {
                if (!db.SanPhams.Any(sp => sp.SanPhamId == sanPhamId)) return HttpNotFound();
                db.YeuThichs.Add(new YeuThich { TaiKhoanId = id, SanPhamId = sanPhamId, NgayTao = DateTime.Now });
                daThich = true;
            }
            db.SaveChanges();

            var thongBao = daThich ? "Đã thêm vào danh sách yêu thích." : "Đã bỏ khỏi danh sách yêu thích.";
            if (Request.IsAjaxRequest()) return Json(new { ok = true, daThich, thongBao });

            TempData["ThongBaoThanhCong"] = thongBao;
            return Redirect(Request.UrlReferrer?.ToString() ?? Url.Action("YeuThich"));
        }

        // ===================== HỖ TRỢ =====================

        private static string TaoMaNgauNhien(int soByte)
        {
            var b = new byte[soByte];
            using (var rng = new RNGCryptoServiceProvider()) rng.GetBytes(b);
            return Convert.ToBase64String(b).Replace("+", "-").Replace("/", "_").TrimEnd('=');
        }

        protected override void Dispose(bool disposing)
        {
            db.Dispose();
            base.Dispose(disposing);
        }
    }
}
