using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.Entity;
using System.Linq;
using ShopHoaQua.Data;
using ShopHoaQua.Models;

namespace ShopHoaQua.Services
{
    public static class CauHinhVanChuyen
    {
        public const decimal MIEN_PHI_TU = 500000;
        public const decimal PHI_NOI_THANH = 20000;
        public const decimal PHI_TINH_KHAC = 35000;
        public const string TINH_NOI_THANH = "Hồ Chí Minh";
    }

    public class KetQuaTinhTien
    {
        public decimal TamTinh { get; set; }
        public decimal PhiVanChuyen { get; set; }
        public bool ChuaChonTinh { get; set; }
        public decimal GiamGia { get; set; }
        public decimal TongTien { get; set; }

        public MaGiamGia MaApDung { get; set; }
        public bool CoNhapMa { get; set; }
        public string ThongBaoMa { get; set; }

        public decimal ConThieuMienPhiShip { get; set; }
    }

    public class DonHangService
    {
        private readonly ShopHoaQuaContext _db;

        public DonHangService(ShopHoaQuaContext db)
        {
            _db = db;
        }

        // ===================== TÍNH TIỀN =====================
        public static decimal TinhPhiVanChuyen(decimal tamTinh, string tinhThanh)
        {
            if (tamTinh >= CauHinhVanChuyen.MIEN_PHI_TU) return 0;
            return LaNoiThanh(tinhThanh) ? CauHinhVanChuyen.PHI_NOI_THANH : CauHinhVanChuyen.PHI_TINH_KHAC;
        }

        public static bool LaNoiThanh(string tinhThanh)
        {
            return !string.IsNullOrWhiteSpace(tinhThanh) &&
                   tinhThanh.IndexOf(CauHinhVanChuyen.TINH_NOI_THANH, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static string ChuanHoaMa(string ma)
        {
            return (ma ?? "").Trim().ToUpperInvariant();
        }

        public MaGiamGia TimMa(string ma)
        {
            ma = ChuanHoaMa(ma);
            if (ma.Length == 0) return null;
            return _db.MaGiamGias.FirstOrDefault(m => m.Ma == ma);
        }

        public static string KiemTraMa(MaGiamGia ma, decimal tamTinh)
        {
            if (ma == null) return "Mã giảm giá không tồn tại.";
            if (!ma.KichHoat) return "Mã giảm giá đã ngừng áp dụng.";
            if (ma.ChuaToiNgay) return "Mã giảm giá áp dụng từ ngày " + ma.NgayBatDau.Value.ToString("dd/MM/yyyy") + ".";
            if (ma.HetHan) return "Mã giảm giá đã hết hạn.";
            if (ma.HetLuot) return "Mã giảm giá đã hết lượt sử dụng.";
            if (tamTinh < ma.DonToiThieu)
                return "Đơn hàng cần tối thiểu " + ma.DonToiThieu.ToString("#,##0") + "đ để dùng mã này (còn thiếu "
                       + (ma.DonToiThieu - tamTinh).ToString("#,##0") + "đ).";
            return null;
        }

        public static decimal TinhSoTienGiam(MaGiamGia ma, decimal tamTinh)
        {
            decimal giam = ma.Loai == MaGiamGia.LOAI_PHAN_TRAM
                ? Math.Round(tamTinh * ma.GiaTri / 100 / 1000, MidpointRounding.AwayFromZero) * 1000   // làm tròn nghìn đồng
                : ma.GiaTri;

            if (ma.Loai == MaGiamGia.LOAI_PHAN_TRAM && ma.GiamToiDa.HasValue && giam > ma.GiamToiDa.Value)
                giam = ma.GiamToiDa.Value;

            return Math.Min(giam, tamTinh);
        }

        public KetQuaTinhTien TinhTien(decimal tamTinh, string tinhThanh, string maGiamGia)
        {
            var kq = new KetQuaTinhTien
            {
                TamTinh = tamTinh,
                ChuaChonTinh = string.IsNullOrWhiteSpace(tinhThanh),
                CoNhapMa = ChuanHoaMa(maGiamGia).Length > 0
            };

            kq.PhiVanChuyen = kq.ChuaChonTinh && tamTinh < CauHinhVanChuyen.MIEN_PHI_TU
                ? 0
                : TinhPhiVanChuyen(tamTinh, tinhThanh);
            kq.ConThieuMienPhiShip = Math.Max(0, CauHinhVanChuyen.MIEN_PHI_TU - tamTinh);

            if (kq.CoNhapMa)
            {
                var ma = TimMa(maGiamGia);
                var loi = KiemTraMa(ma, tamTinh);
                if (loi == null)
                {
                    kq.MaApDung = ma;
                    kq.GiamGia = TinhSoTienGiam(ma, tamTinh);
                    kq.ThongBaoMa = "Đã áp dụng mã " + ma.Ma + ": " + ma.MoTaGiaTri + ".";
                }
                else
                {
                    kq.ThongBaoMa = loi;
                }
            }

            kq.TongTien = Math.Max(0, kq.TamTinh - kq.GiamGia + kq.PhiVanChuyen);
            return kq;
        }

        // ===================== TỒN KHO =====================

        /// <summary>
        /// Trừ kho có điều kiện (chỉ trừ khi còn đủ hàng) + ghi lịch sử kho. Gọi bên trong transaction.
        /// Trả về false nếu không đủ hàng.
        /// </summary>
        public bool TruKho(int sanPhamId, int soLuong, string lyDo, string nguoi, int? donHangId)
        {
            int soDong = _db.Database.ExecuteSqlCommand(
                "UPDATE SanPhams SET SoLuongTon = SoLuongTon - @p0 " +
                "WHERE SanPhamId = @p1 AND ConHang = 1 AND SoLuongTon >= @p0",
                soLuong, sanPhamId);
            if (soDong == 0) return false;
            GhiLichSuKho(sanPhamId, -soLuong, lyDo, nguoi, donHangId);
            return true;
        }

        public void CongKho(int sanPhamId, int soLuong, string lyDo, string nguoi, int? donHangId)
        {
            _db.Database.ExecuteSqlCommand(
                "UPDATE SanPhams SET SoLuongTon = SoLuongTon + @p0 WHERE SanPhamId = @p1", soLuong, sanPhamId);
            GhiLichSuKho(sanPhamId, soLuong, lyDo, nguoi, donHangId);
        }

        /// <summary>Ghi 1 dòng lịch sử kho, TonSau lấy từ tồn kho hiện tại trong CSDL.</summary>
        public void GhiLichSuKho(int sanPhamId, int thayDoi, string lyDo, string nguoi, int? donHangId)
        {
            if (thayDoi == 0) return;
            _db.Database.ExecuteSqlCommand(
                "INSERT INTO LichSuKhos (SanPhamId, ThayDoi, TonSau, LyDo, NguoiThucHien, DonHangId, NgayTao) " +
                "SELECT SanPhamId, @thayDoi, SoLuongTon, @lyDo, @nguoi, @donHangId, GETDATE() FROM SanPhams WHERE SanPhamId = @sanPhamId",
                P("@sanPhamId", sanPhamId), P("@thayDoi", thayDoi), P("@lyDo", Cat(lyDo, 200)),
                P("@nguoi", Cat(nguoi ?? "Hệ thống", 100)), P("@donHangId", donHangId));
        }

        private static string Cat(string s, int max) => s == null ? null : (s.Length > max ? s.Substring(0, max) : s);

        /// <summary>Tham số SQL cho phép giá trị null.</summary>
        private static System.Data.SqlClient.SqlParameter P(string ten, object giaTri)
            => new System.Data.SqlClient.SqlParameter(ten, giaTri ?? DBNull.Value);

        // ===================== TRẠNG THÁI ĐƠN =====================
        public static string[] TrangThaiTiepTheo(string hienTai)
        {
            switch (hienTai)
            {
                case TrangThaiDonHang.ChoThanhToan: return new[] { TrangThaiDonHang.DaHuy };
                case TrangThaiDonHang.ChoXuLy: return new[] { TrangThaiDonHang.DangGiao, TrangThaiDonHang.DaHuy };
                case TrangThaiDonHang.DangGiao: return new[] { TrangThaiDonHang.HoanThanh, TrangThaiDonHang.DaHuy };
                default: return new string[0];
            }
        }

        /// <summary>
        /// Đổi trạng thái bằng 1 câu UPDATE có điều kiện "trạng thái cũ" để 2 người bấm cùng lúc không làm sai dữ liệu.
        /// </summary>
        public string DoiTrangThai(int donHangId, string trangThaiMoi, string nguoi = "Quản trị viên")
        {
            var dh = _db.DonHangs.AsNoTracking().FirstOrDefault(d => d.DonHangId == donHangId);
            if (dh == null) return "Không tìm thấy đơn hàng.";
            if (!TrangThaiTiepTheo(dh.TrangThai).Contains(trangThaiMoi))
                return $"Không thể chuyển đơn từ \"{dh.TrangThai}\" sang \"{trangThaiMoi}\".";

            if (trangThaiMoi == TrangThaiDonHang.DaHuy) return HuyDon(donHangId, nguoi, "Quản trị viên huỷ đơn");

            int soDong = _db.Database.ExecuteSqlCommand(
                "UPDATE DonHangs SET TrangThai = @p0, NgayCapNhat = GETDATE(), " +
                "DaThanhToan = CASE WHEN @p0 = @p3 AND PhuongThucThanhToan = @p4 THEN 1 ELSE DaThanhToan END, " +
                "NgayThanhToan = CASE WHEN @p0 = @p3 AND PhuongThucThanhToan = @p4 AND NgayThanhToan IS NULL THEN GETDATE() ELSE NgayThanhToan END " +
                "WHERE DonHangId = @p1 AND TrangThai = @p2",
                trangThaiMoi, donHangId, dh.TrangThai, TrangThaiDonHang.HoanThanh, PhuongThucThanhToan.COD);

            if (soDong == 0) return "Đơn vừa được người khác cập nhật, vui lòng tải lại trang.";
            LamMoi(donHangId);
            EmailService.GuiCapNhatDon(donHangId);
            return null;
        }

        /// <summary>
        /// Huỷ đơn an toàn: đổi trạng thái bằng UPDATE có điều kiện trước, chỉ khi đổi thành công mới hoàn kho
        /// (tránh 2 lần huỷ cùng lúc cộng kho 2 lần). Đơn QR chưa trả tiền thì chưa trừ kho nên không cộng lại.
        /// </summary>
        public string HuyDon(int donHangId, string nguoi = "Khách hàng", string lyDo = "Huỷ đơn")
        {
            using (var giaoDich = _db.Database.BeginTransaction())
            {
                try
                {
                    int soDong = _db.Database.ExecuteSqlCommand(
                        "UPDATE DonHangs SET TrangThai = @p0, NgayCapNhat = GETDATE() " +
                        "WHERE DonHangId = @p1 AND TrangThai IN (@p2, @p3, @p4)",
                        TrangThaiDonHang.DaHuy, donHangId,
                        TrangThaiDonHang.ChoThanhToan, TrangThaiDonHang.ChoXuLy, TrangThaiDonHang.DangGiao);

                    if (soDong == 0)
                    {
                        giaoDich.Rollback();
                        var tt = _db.DonHangs.Where(d => d.DonHangId == donHangId).Select(d => d.TrangThai).FirstOrDefault();
                        return tt == null ? "Không tìm thấy đơn hàng." : $"Đơn đang ở trạng thái \"{tt}\" nên không huỷ được.";
                    }

                    var dh = _db.DonHangs.AsNoTracking().Include(d => d.ChiTietDonHangs).First(d => d.DonHangId == donHangId);

                    if (dh.DaTruKho)
                    {
                        foreach (var ct in dh.ChiTietDonHangs)
                            CongKho(ct.SanPhamId, ct.SoLuong, lyDo + " " + dh.MaHienThi, nguoi, dh.DonHangId);

                        _db.Database.ExecuteSqlCommand("UPDATE DonHangs SET DaTruKho = 0 WHERE DonHangId = @p0", donHangId);
                    }

                    if (!string.IsNullOrEmpty(dh.MaGiamGiaApDung))
                    {
                        _db.Database.ExecuteSqlCommand(
                            "UPDATE MaGiamGias SET DaDung = DaDung - 1 WHERE Ma = @p0 AND DaDung > 0",
                            dh.MaGiamGiaApDung);
                    }

                    giaoDich.Commit();
                }
                catch
                {
                    giaoDich.Rollback();
                    throw;
                }
            }
            LamMoi(donHangId);
            EmailService.GuiCapNhatDon(donHangId);
            return null;
        }

        // ===================== THANH TOÁN QR =====================

        public class KetQuaThanhToan
        {
            public bool ThanhCong { get; set; }
            public bool ThieuHang { get; set; }
            public string ThongBao { get; set; }
        }

        /// <summary>
        /// Ghi nhận đơn đã nhận được tiền và TRỪ TỒN KHO ngay lúc này (đơn QR chưa trừ kho lúc đặt).
        /// - Đủ hàng: trừ kho, đơn sang "Chờ xử lý" để cửa hàng đóng gói.
        /// - Thiếu hàng (đã bị người khác mua hết trong lúc chờ chuyển khoản): vẫn ghi nhận đã trả tiền,
        ///   không trừ kho, ghi chú cho admin liên hệ khách / hoàn tiền.
        /// Gọi từ SePay (tự động) hoặc admin bấm "Đã nhận tiền".
        /// </summary>
        public KetQuaThanhToan XacNhanThanhToan(int donHangId, string maGiaoDich, string nguoi)
        {
            var dh = _db.DonHangs.AsNoTracking().Include(d => d.ChiTietDonHangs.Select(c => c.SanPham))
                        .FirstOrDefault(d => d.DonHangId == donHangId);
            if (dh == null) return new KetQuaThanhToan { ThongBao = "Không tìm thấy đơn hàng." };
            if (dh.DaThanhToan) return new KetQuaThanhToan { ThongBao = "Đơn đã được thanh toán trước đó." };
            if (dh.TrangThai == TrangThaiDonHang.DaHuy || dh.TrangThai == TrangThaiDonHang.HoanThanh)
                return new KetQuaThanhToan { ThongBao = $"Đơn đang ở trạng thái \"{dh.TrangThai}\"." };

            string spThieu = null;

            // Lần 1: đánh dấu đã thanh toán + trừ kho trong cùng 1 transaction
            using (var giaoDich = _db.Database.BeginTransaction())
            {
                try
                {
                    int soDong = _db.Database.ExecuteSqlCommand(
                        "UPDATE DonHangs SET DaThanhToan = 1, NgayThanhToan = GETDATE(), NgayCapNhat = GETDATE(), MaGiaoDich = @ma, " +
                        "TrangThai = CASE WHEN TrangThai = @cho THEN @xuLy ELSE TrangThai END " +
                        "WHERE DonHangId = @id AND DaThanhToan = 0 AND TrangThai IN (@cho, @xuLy, @giao)",
                        P("@id", donHangId), P("@ma", maGiaoDich), P("@cho", TrangThaiDonHang.ChoThanhToan),
                        P("@xuLy", TrangThaiDonHang.ChoXuLy), P("@giao", TrangThaiDonHang.DangGiao));

                    if (soDong == 0)
                    {
                        giaoDich.Rollback();
                        return new KetQuaThanhToan { ThongBao = "Đơn vừa được cập nhật bởi người khác." };
                    }

                    if (!dh.DaTruKho)
                    {
                        foreach (var ct in dh.ChiTietDonHangs)
                        {
                            if (!TruKho(ct.SanPhamId, ct.SoLuong, "Bán - đơn " + dh.MaHienThi + " (đã thanh toán QR)", nguoi, dh.DonHangId))
                            {
                                spThieu = ct.SanPham != null ? ct.SanPham.TenSanPham : "#" + ct.SanPhamId;
                                break;
                            }
                        }
                        if (spThieu == null)
                            _db.Database.ExecuteSqlCommand("UPDATE DonHangs SET DaTruKho = 1 WHERE DonHangId = @p0", donHangId);
                    }

                    if (spThieu == null) giaoDich.Commit();
                    else giaoDich.Rollback();
                }
                catch
                {
                    giaoDich.Rollback();
                    throw;
                }
            }

            if (spThieu != null)
            {
                // Lần 2: không đủ hàng -> vẫn ghi nhận tiền đã vào, để admin xử lý hoàn tiền
                _db.Database.ExecuteSqlCommand(
                    "UPDATE DonHangs SET DaThanhToan = 1, NgayThanhToan = GETDATE(), NgayCapNhat = GETDATE(), MaGiaoDich = @ma, " +
                    "TrangThai = CASE WHEN TrangThai = @cho THEN @xuLy ELSE TrangThai END, GhiChuHeThong = @ghiChu " +
                    "WHERE DonHangId = @id AND DaThanhToan = 0",
                    P("@id", donHangId), P("@ma", maGiaoDich), P("@cho", TrangThaiDonHang.ChoThanhToan), P("@xuLy", TrangThaiDonHang.ChoXuLy),
                    P("@ghiChu", Cat($"Đã nhận tiền lúc {DateTime.Now:HH:mm dd/MM} nhưng \"{spThieu}\" không còn đủ hàng. Liên hệ khách để đổi sản phẩm hoặc hoàn tiền.", 500)));
            }

            LamMoi(donHangId);
            EmailService.GuiDaThanhToan(donHangId);
            return new KetQuaThanhToan
            {
                ThanhCong = true,
                ThieuHang = spThieu != null,
                ThongBao = spThieu == null
                    ? "Đã nhận thanh toán, tồn kho đã được trừ."
                    : $"Đã nhận thanh toán nhưng \"{spThieu}\" không đủ hàng – cần liên hệ khách."
            };
        }

        public static int SoPhutGiuDonQR => QrThanhToan.SO_PHUT_HIEU_LUC;

        /// <summary>Huỷ các đơn QR quá hạn chưa thanh toán (chỉ hoàn lượt mã giảm giá vì chưa trừ kho).</summary>
        public int HuyDonQuaHan()
        {
            var moc = DateTime.Now.AddMinutes(-SoPhutGiuDonQR);
            var dsId = _db.DonHangs
                .Where(d => d.TrangThai == TrangThaiDonHang.ChoThanhToan && !d.DaThanhToan && d.NgayDat < moc)
                .Select(d => d.DonHangId).ToList();
            int dem = 0;
            foreach (var id in dsId)
            {
                if (HuyDon(id, "Hệ thống", "Quá hạn thanh toán QR") == null)
                {
                    _db.Database.ExecuteSqlCommand(
                        "UPDATE DonHangs SET GhiChuHeThong = @p1 WHERE DonHangId = @p0",
                        id, $"Tự huỷ: quá {SoPhutGiuDonQR} phút chưa nhận được chuyển khoản.");
                    dem++;
                }
            }
            return dem;
        }

        /// <summary>Nếu context đang theo dõi đơn này thì đọc lại từ CSDL (vì vừa sửa bằng SQL trực tiếp).</summary>
        private void LamMoi(int donHangId)
        {
            var local = _db.DonHangs.Local.FirstOrDefault(d => d.DonHangId == donHangId);
            if (local != null) _db.Entry(local).Reload();
        }
    }

    public static class QrThanhToan
    {
        public static string MaNganHang => ConfigurationManager.AppSettings["QR_MaNganHang"] ?? "970422";
        public static string SoTaiKhoan => ConfigurationManager.AppSettings["QR_SoTaiKhoan"] ?? "0123456789";
        public static string TenTaiKhoan => ConfigurationManager.AppSettings["QR_TenTaiKhoan"] ?? "FRUITBEN SHOP";
        public static string TenNganHang => ConfigurationManager.AppSettings["QR_TenNganHang"] ?? "MB Bank";

        /// <summary>Số phút giữ đơn chờ chuyển khoản (Web.config: QR_SoPhutGiuDon, mặc định 15).</summary>
        public static int SO_PHUT_HIEU_LUC => Helpers.CauHinh.DocSo("QR_SoPhutGiuDon", 15);

        public static string TaoLinkAnh(decimal soTien, string noiDung)
        {
            return string.Format("https://img.vietqr.io/image/{0}-{1}-compact2.png?amount={2}&addInfo={3}&accountName={4}",
                MaNganHang, SoTaiKhoan, (long)soTien,
                Uri.EscapeDataString(noiDung), Uri.EscapeDataString(TenTaiKhoan));
        }
    }
}
