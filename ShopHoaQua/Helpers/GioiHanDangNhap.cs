using System;
using System.Runtime.Caching;

namespace ShopHoaQua.Helpers
{
    /// <summary>
    /// Chống dò mật khẩu: sai quá SO_LAN_TOI_DA lần liên tiếp cho cùng 1 email thì khoá đăng nhập SO_PHUT_KHOA phút.
    /// Lưu trong bộ nhớ (MemoryCache) - khởi động lại web thì đếm lại từ đầu.
    /// </summary>
    public static class GioiHanDangNhap
    {
        public const int SO_LAN_TOI_DA = 5;
        public const int SO_PHUT_KHOA = 10;

        private static readonly MemoryCache Bo = MemoryCache.Default;

        private class TrangThai
        {
            public int SoLanSai;
            public DateTime? KhoaDen;
        }

        private static string Khoa(string email) => "dn:" + (email ?? "").Trim().ToLowerInvariant();

        /// <summary>Trả về số phút còn bị khoá (0 = không bị khoá).</summary>
        public static int ConKhoa(string email)
        {
            var tt = Bo.Get(Khoa(email)) as TrangThai;
            if (tt?.KhoaDen == null) return 0;
            var con = tt.KhoaDen.Value - DateTime.Now;
            return con.TotalSeconds > 0 ? (int)Math.Ceiling(con.TotalMinutes) : 0;
        }

        /// <summary>Ghi 1 lần sai, trả về số lần còn được thử.</summary>
        public static int GhiSai(string email)
        {
            var k = Khoa(email);
            var tt = Bo.Get(k) as TrangThai ?? new TrangThai();
            if (tt.KhoaDen.HasValue && tt.KhoaDen < DateTime.Now) tt = new TrangThai();
            tt.SoLanSai++;
            if (tt.SoLanSai >= SO_LAN_TOI_DA) tt.KhoaDen = DateTime.Now.AddMinutes(SO_PHUT_KHOA);
            Bo.Set(k, tt, DateTimeOffset.Now.AddMinutes(SO_PHUT_KHOA + 5));
            return Math.Max(0, SO_LAN_TOI_DA - tt.SoLanSai);
        }

        public static void XoaDem(string email) => Bo.Remove(Khoa(email));
    }
}
