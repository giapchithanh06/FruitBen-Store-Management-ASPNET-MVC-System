namespace ShopHoaQua.Models
{
    public static class TrangThaiDonHang
    {
        /// <summary>Đơn chuyển khoản QR đang chờ tiền về (chưa trừ kho).</summary>
        public const string ChoThanhToan = "Chờ thanh toán";
        public const string ChoXuLy = "Chờ xử lý";
        public const string DangGiao = "Đang giao";
        public const string HoanThanh = "Hoàn thành";
        public const string DaHuy = "Đã hủy";

        public static readonly string[] TatCa = { ChoThanhToan, ChoXuLy, DangGiao, HoanThanh, DaHuy };
    }
}
