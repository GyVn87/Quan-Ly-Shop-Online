using static Quan_Ly_Shop_Online.Models.OrderModel;

namespace Quan_Ly_Shop_Online.Helpers {
    public static class OrderStatusMapper {
        public static OrderStatus FromIntToStatus(int statusValue) => statusValue switch {
            1 => OrderStatus.Completed,
            2 => OrderStatus.Processing,
            3 => OrderStatus.Cancelled,
            _ => throw new ArgumentOutOfRangeException(nameof(statusValue), $"Trạng thái đơn hàng không hợp lệ: {statusValue}")
        };
    }
}
