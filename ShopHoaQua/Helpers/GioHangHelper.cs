using System;
using System.Diagnostics;
using System.Linq;
using System.Web;
using Newtonsoft.Json;
using ShopHoaQua.Data;
using ShopHoaQua.Models;

namespace ShopHoaQua.Helpers
{
    /// <summary>
    /// Giữ giỏ hàng của khách ĐÃ ĐĂNG NHẬP trong CSDL (cột TaiKhoans.GioHangLuu, dạng JSON),
    /// để hết phiên / đăng xuất / đổi máy vẫn còn giỏ. Khách vãng lai vẫn dùng Session như cũ.
    /// </summary>
    public static class GioHangHelper
    {
        public const string SESSION_KEY = "GioHang";

        public static GioHang Lay(HttpSessionStateBase session)
        {
            var gio = session[SESSION_KEY] as GioHang;
            if (gio == null)
            {
                gio = new GioHang();
                session[SESSION_KEY] = gio;
            }
            return gio;
        }

        /// <summary>Ghi giỏ vào Session và (nếu đã đăng nhập) vào CSDL.</summary>
        public static void Luu(HttpSessionStateBase session, GioHang gio)
        {
            session[SESSION_KEY] = gio;
            var taiKhoanId = PhienDangNhap.LayTaiKhoanId(session);
            if (taiKhoanId == null) return;

            try
            {
                using (var db = new ShopHoaQuaContext())
                {
                    var json = gio.Items.Count == 0 ? null
                        : JsonConvert.SerializeObject(gio.Items.Select(i => new { i.SanPhamId, i.SoLuong }));
                    db.Database.ExecuteSqlCommand(
                        "UPDATE TaiKhoans SET GioHangLuu = @p0 WHERE TaiKhoanId = @p1",
                        (object)json ?? "", taiKhoanId.Value);
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError("GioHangHelper.Luu: " + ex.Message);
            }
        }

        private class DongLuu
        {
            public int SanPhamId { get; set; }
            public int SoLuong { get; set; }
        }

        /// <summary>
        /// Khi đăng nhập: gộp giỏ đã lưu của tài khoản với giỏ đang có trong phiên
        /// (cùng sản phẩm thì lấy số lượng lớn hơn, không vượt tồn kho), rồi lưu lại.
        /// </summary>
        public static void GopKhiDangNhap(HttpSessionStateBase session, TaiKhoan taiKhoan)
        {
            if (taiKhoan == null) return;
            try
            {
                var gio = Lay(session);
                if (!string.IsNullOrWhiteSpace(taiKhoan.GioHangLuu))
                {
                    var daLuu = JsonConvert.DeserializeObject<DongLuu[]>(taiKhoan.GioHangLuu) ?? new DongLuu[0];
                    var dsId = daLuu.Select(x => x.SanPhamId).ToList();
                    using (var db = new ShopHoaQuaContext())
                    {
                        var sps = db.SanPhams.Where(sp => dsId.Contains(sp.SanPhamId) && sp.ConHang && sp.SoLuongTon > 0)
                                    .ToDictionary(sp => sp.SanPhamId);
                        foreach (var dong in daLuu)
                        {
                            SanPham sp;
                            if (!sps.TryGetValue(dong.SanPhamId, out sp)) continue;
                            var dangCo = gio.Items.FirstOrDefault(i => i.SanPhamId == sp.SanPhamId);
                            int muonCo = Math.Min(Math.Max(dong.SoLuong, dangCo?.SoLuong ?? 0), sp.SoLuongTon);
                            if (dangCo == null) gio.ThemSanPham(sp, muonCo);
                            else dangCo.SoLuong = muonCo;
                        }
                    }
                }
                session[SESSION_KEY] = gio;
                Luu(session, gio);
            }
            catch (Exception ex)
            {
                Trace.TraceError("GioHangHelper.GopKhiDangNhap: " + ex.Message);
            }
        }
    }
}
