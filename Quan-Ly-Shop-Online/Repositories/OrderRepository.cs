using Microsoft.Data.SqlClient;
using Quan_Ly_Shop_Online.Data;
using Quan_Ly_Shop_Online.Events;
using Quan_Ly_Shop_Online.Helpers;
using Quan_Ly_Shop_Online.Models;
using System.Data;
using System.Net.WebSockets;
using static Quan_Ly_Shop_Online.Models.OrderModel;

namespace Quan_Ly_Shop_Online.Repositories {
    public class OrderRepository {
        public List<OrderModel> GetAll() {
            List<OrderModel> result = new();
            const string query = """
                SELECT Id, CustomerName, PurchaseDate, TotalPrice, Status
                FROM Orders
                """;

            DataTable table = DatabaseHelper.ExecuteQuery(query);

            foreach (DataRow row in table.Rows) {
                result.Add(new OrderModel {
                    Id = row["Id"]?.ToString() ?? String.Empty,
                    CustomerName = row["CustomerName"]?.ToString() ?? String.Empty,
                    PurchaseDate = (DateTime)row["PurchaseDate"],
                    TotalPrice = Convert.ToInt32(row["TotalPrice"]),
                    Status = OrderStatusMapper.FromIntToStatus(Convert.ToInt32(row["Status"]))
                });
            }

            return result;
        }

        public string CreateOrder(string customerName,
                                  int totalPrice,
                                  OrderStatus status,
                                  IEnumerable<OrderItemModel> details) {
            string newOrderId = DatabaseHelper.ExecuteTransaction((connection, transaction) => {
                List<OrderItemModel> detailsList = details.ToList();
                string newOrderId = string.Empty;
                const string insertOrderQuery = """
                    INSERT INTO Orders (CustomerName, PurchaseDate, TotalPrice, Status)
                    OUTPUT INSERTED.Id
                    VALUES (@customerName, SYSDATETIME(), @totalPrice, @status);
                """;
                using var insertOrderCommand = new SqlCommand(insertOrderQuery, connection, transaction);
                insertOrderCommand.Parameters.AddRange([
                    new("@customerName", customerName),
                    new("@totalPrice", totalPrice),
                    new("@status", (int)status)
                ]);
                object? orderIdObject = insertOrderCommand.ExecuteScalar();
                if (orderIdObject is null)
                    throw new InvalidOperationException("Không thể lấy được mã đơn hàng vừa tạo");
                newOrderId = orderIdObject.ToString() ?? string.Empty;

                const string insertDetailQuery = """
                    INSERT INTO OrderDetails (OrderId, ProductId, Quantity)
                    VALUES (@orderId, @productId, @quantity);
                """;
                const string updateStockQuery = """
                    UPDATE Products
                    SET Stock = Stock - @quantity
                    WHERE Id = @productId AND Stock >= @Quantity;
                """;
                foreach (OrderItemModel item in detailsList) {
                    using var insertDetailCommand = new SqlCommand(insertDetailQuery, connection, transaction);
                    insertDetailCommand.Parameters.AddRange([
                        new("@orderId", newOrderId),
                        new("@productId", item.ProductId),
                        new("@quantity", item.Quantity),
                    ]);
                    insertDetailCommand.ExecuteNonQuery();

                    using var updateStockCommand = new SqlCommand(updateStockQuery, connection, transaction);
                    updateStockCommand.Parameters.AddRange([
                        new("@quantity", item.Quantity),
                        new("@productId", item.ProductId)
                    ]);
                    int affectedRows = updateStockCommand.ExecuteNonQuery();
                    if (affectedRows == 0)
                        throw new InvalidOperationException($"Sản phẩm '{item!.Product!.ProductName}' không đủ tồn kho.");
                }

                return newOrderId;
            });

            ShopEvents.NotifyOrdersChanged();
            ShopEvents.NotifyProductsChanged();
            return newOrderId;
        }

        public bool Update(string id, OrderModel updatedOrder) {
            const string query = """
                UPDATE Orders
                SET CustomerName = @customerName,
                    PurchaseDate = @purchaseDate,
                    TotalPrice = @totalPrice,
                    Status = @status
                WHERE Id = @id
                """;
            SqlParameter[] queryParameters = [
                new("@id", id),
                new("@customerName", updatedOrder.CustomerName),
                new("@purchaseDate", updatedOrder.PurchaseDate),
                new("@totalPrice", updatedOrder.TotalPrice),
                new("@status", (int)updatedOrder.Status)
            ];

            bool isSuccess = DatabaseHelper.ExecuteNonQuery(query, queryParameters) > 0;
            if (isSuccess)
                ShopEvents.NotifyOrdersChanged();
            return isSuccess;
        }

        public bool Delete(string id) {
            const string query = """
                DELETE FROM Orders
                WHERE Id = @id
                """;
            SqlParameter[] queryParameters = [
                new("@id", id)
            ];

            bool isSuccess = DatabaseHelper.ExecuteNonQuery(query, queryParameters) > 0;
            if (isSuccess)
                ShopEvents.NotifyOrdersChanged();
            return isSuccess;
        }
    }
}
