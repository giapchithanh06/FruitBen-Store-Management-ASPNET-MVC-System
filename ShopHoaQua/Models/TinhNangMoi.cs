using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ShopHoaQua.Models
{
    /// <summary>Đánh giá sản phẩm - chỉ khách đã nhận hàng (đơn Hoàn thành) mới được đánh giá, mỗi người 1 đánh giá / sản phẩm.</summary>
    [Table("DanhGias")]
    public class DanhGia
    {
        [Key]
        public int DanhGiaId { get; set; }

        public int SanPhamId { get; set; }
        [ForeignKey("SanPhamId")]
        public virtual SanPham SanPham { get; set; }

        public int TaiKhoanId { get; set; }
        [ForeignKey("TaiKhoanId")]
        public virtual TaiKhoan TaiKhoan { get; set; }

        [Range(1, 5, ErrorMessage = "Vui lòng chọn từ 1 đến 5 sao")]
        public int SoSao { get; set; }

        [StringLength(1000, ErrorMessage = "Nhận xét tối đa 1000 ký tự")]
        public string NoiDung { get; set; }

        public DateTime NgayTao { get; set; } = DateTime.Now;

        /// <summary>Admin ẩn đánh giá không phù hợp.</summary>
        public bool BiAn { get; set; }
    }

    /// <summary>Sản phẩm yêu thích của khách.</summary>
    [Table("YeuThichs")]
    public class YeuThich
    {
        [Key]
        public int YeuThichId { get; set; }

        public int TaiKhoanId { get; set; }

        public int SanPhamId { get; set; }
        [ForeignKey("SanPhamId")]
        public virtual SanPham SanPham { get; set; }

        public DateTime NgayTao { get; set; } = DateTime.Now;
    }

    /// <summary>Nhật ký mỗi lần tồn kho thay đổi (đặt hàng, huỷ, admin sửa...).</summary>
    [Table("LichSuKhos")]
    public class LichSuKho
    {
        [Key]
        public int LichSuKhoId { get; set; }

        public int SanPhamId { get; set; }
        [ForeignKey("SanPhamId")]
        public virtual SanPham SanPham { get; set; }

        /// <summary>Số lượng thay đổi: âm = xuất kho, dương = nhập kho.</summary>
        public int ThayDoi { get; set; }

        public int TonSau { get; set; }

        [StringLength(200)]
        public string LyDo { get; set; }

        [StringLength(100)]
        public string NguoiThucHien { get; set; }

        public int? DonHangId { get; set; }

        public DateTime NgayTao { get; set; } = DateTime.Now;
    }

    /// <summary>Giao dịch ngân hàng nhận được từ SePay (lưu để không xử lý trùng và để admin đối soát).</summary>
    [Table("GiaoDichNganHangs")]
    public class GiaoDichNganHang
    {
        [Key]
        public int GiaoDichNganHangId { get; set; }

        /// <summary>Id giao dịch phía SePay (duy nhất).</summary>
        [Required, StringLength(100)]
        public string MaGiaoDich { get; set; }

        [Column(TypeName = "decimal")]
        public decimal SoTien { get; set; }

        public string NoiDung { get; set; }

        [StringLength(100)]
        public string MaThamChieu { get; set; }

        public DateTime? NgayGiaoDich { get; set; }

        /// <summary>Đơn hàng được khớp (null nếu không khớp được đơn nào).</summary>
        public int? DonHangId { get; set; }

        [StringLength(300)]
        public string KetQua { get; set; }

        public DateTime NgayNhan { get; set; } = DateTime.Now;
    }
}
