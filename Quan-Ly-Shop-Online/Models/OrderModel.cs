namespace Quan_Ly_Shop_Online.Models {
    public class OrderModel {
        public string Id { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public DateTime PurchaseDate { get; set; }
        public int TotalPrice { get; set; }
        public OrderStatus Status { get; set; }
        public string StatusString => Status switch {
            OrderStatus.Completed =>    "HOÀN TẤT",
            OrderStatus.Processing =>   "XỬ LÝ",
            OrderStatus.Cancelled =>    "ĐÃ HỦY",
            _ => throw new ArgumentOutOfRangeException(nameof(Status), $"Trạng thái đơn hàng không hợp lệ: {Status}")
        };

        public enum OrderStatus {
            All = 0,
            Completed = 1,
            Processing = 2,
            Cancelled = 3
        }
    }
}
