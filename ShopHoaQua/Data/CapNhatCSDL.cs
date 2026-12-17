using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Diagnostics;

namespace ShopHoaQua.Data
{
    /// <summary>
    /// Tự bổ sung bảng / cột mới vào CSDL QL_TraiCay khi ứng dụng khởi động (Application_Start).
    /// Mỗi câu lệnh đều kiểm tra "đã có chưa" nên chạy bao nhiêu lần cũng an toàn,
    /// không cần chạy script SQL bằng tay hay Migration.
    /// </summary>
    public static class CapNhatCSDL
    {
        private static readonly string[] CAC_LENH =
        {
            // ----- TaiKhoans: đăng nhập Google, quên mật khẩu, lưu giỏ hàng -----
            "IF COL_LENGTH('TaiKhoans','GoogleId') IS NULL ALTER TABLE TaiKhoans ADD GoogleId NVARCHAR(100) NULL",
            "IF COL_LENGTH('TaiKhoans','FacebookId') IS NULL ALTER TABLE TaiKhoans ADD FacebookId NVARCHAR(100) NULL",
            "IF COL_LENGTH('TaiKhoans','AnhDaiDien') IS NULL ALTER TABLE TaiKhoans ADD AnhDaiDien NVARCHAR(500) NULL",
            "IF COL_LENGTH('TaiKhoans','MaDatLaiMatKhau') IS NULL ALTER TABLE TaiKhoans ADD MaDatLaiMatKhau NVARCHAR(100) NULL",
            "IF COL_LENGTH('TaiKhoans','HanDatLaiMatKhau') IS NULL ALTER TABLE TaiKhoans ADD HanDatLaiMatKhau DATETIME NULL",
            "IF COL_LENGTH('TaiKhoans','GioHangLuu') IS NULL ALTER TABLE TaiKhoans ADD GioHangLuu NVARCHAR(MAX) NULL",

            // ----- DonHangs: thanh toán QR tự động -----
            // Đơn cũ đều đã trừ kho lúc đặt nên mặc định DaTruKho = 1
            "IF COL_LENGTH('DonHangs','DaTruKho') IS NULL ALTER TABLE DonHangs ADD DaTruKho BIT NOT NULL CONSTRAINT DF_DonHangs_DaTruKho DEFAULT 1",
            "IF COL_LENGTH('DonHangs','NgayThanhToan') IS NULL ALTER TABLE DonHangs ADD NgayThanhToan DATETIME NULL",
            "IF COL_LENGTH('DonHangs','MaGiaoDich') IS NULL ALTER TABLE DonHangs ADD MaGiaoDich NVARCHAR(100) NULL",
            "IF COL_LENGTH('DonHangs','GhiChuHeThong') IS NULL ALTER TABLE DonHangs ADD GhiChuHeThong NVARCHAR(500) NULL",

            // ----- LienHes: ghi nhận lúc xử lý -----
            "IF COL_LENGTH('LienHes','NgayXuLy') IS NULL ALTER TABLE LienHes ADD NgayXuLy DATETIME NULL",

            // ----- Bảng mới -----
            @"IF OBJECT_ID('DanhGias') IS NULL CREATE TABLE DanhGias (
                DanhGiaId INT IDENTITY(1,1) PRIMARY KEY,
                SanPhamId INT NOT NULL CONSTRAINT FK_DanhGias_SanPhams REFERENCES SanPhams(SanPhamId) ON DELETE CASCADE,
                TaiKhoanId INT NOT NULL CONSTRAINT FK_DanhGias_TaiKhoans REFERENCES TaiKhoans(TaiKhoanId) ON DELETE CASCADE,
                SoSao INT NOT NULL,
                NoiDung NVARCHAR(1000) NULL,
                NgayTao DATETIME NOT NULL,
                BiAn BIT NOT NULL CONSTRAINT DF_DanhGias_BiAn DEFAULT 0,
                CONSTRAINT UQ_DanhGias UNIQUE (SanPhamId, TaiKhoanId))",

            @"IF OBJECT_ID('YeuThichs') IS NULL CREATE TABLE YeuThichs (
                YeuThichId INT IDENTITY(1,1) PRIMARY KEY,
                TaiKhoanId INT NOT NULL CONSTRAINT FK_YeuThichs_TaiKhoans REFERENCES TaiKhoans(TaiKhoanId) ON DELETE CASCADE,
                SanPhamId INT NOT NULL CONSTRAINT FK_YeuThichs_SanPhams REFERENCES SanPhams(SanPhamId) ON DELETE CASCADE,
                NgayTao DATETIME NOT NULL,
                CONSTRAINT UQ_YeuThichs UNIQUE (TaiKhoanId, SanPhamId))",

            @"IF OBJECT_ID('LichSuKhos') IS NULL CREATE TABLE LichSuKhos (
                LichSuKhoId INT IDENTITY(1,1) PRIMARY KEY,
                SanPhamId INT NOT NULL CONSTRAINT FK_LichSuKhos_SanPhams REFERENCES SanPhams(SanPhamId) ON DELETE CASCADE,
                ThayDoi INT NOT NULL,
                TonSau INT NOT NULL,
                LyDo NVARCHAR(200) NULL,
                NguoiThucHien NVARCHAR(100) NULL,
                DonHangId INT NULL,
                NgayTao DATETIME NOT NULL)",

            @"IF OBJECT_ID('GiaoDichNganHangs') IS NULL CREATE TABLE GiaoDichNganHangs (
                GiaoDichNganHangId INT IDENTITY(1,1) PRIMARY KEY,
                MaGiaoDich NVARCHAR(100) NOT NULL CONSTRAINT UQ_GiaoDichNganHangs_Ma UNIQUE,
                SoTien DECIMAL(18,2) NOT NULL,
                NoiDung NVARCHAR(MAX) NULL,
                MaThamChieu NVARCHAR(100) NULL,
                NgayGiaoDich DATETIME NULL,
                DonHangId INT NULL,
                KetQua NVARCHAR(300) NULL,
                NgayNhan DATETIME NOT NULL)"
        };

        public static void ChayNeuCan()
        {
            var cs = ConfigurationManager.ConnectionStrings["ShopHoaQuaContext"]?.ConnectionString;
            if (string.IsNullOrEmpty(cs)) return;

            try
            {
                using (var ketNoi = new SqlConnection(cs))
                {
                    ketNoi.Open();
                    foreach (var sql in CAC_LENH)
                    {
                        using (var lenh = new SqlCommand(sql, ketNoi))
                        {
                            lenh.ExecuteNonQuery();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Không chặn ứng dụng khởi động; lỗi sẽ hiện ở Output của Visual Studio
                Trace.TraceError("CapNhatCSDL: " + ex);
            }
        }
    }
}
