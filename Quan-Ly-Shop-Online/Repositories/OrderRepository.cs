using Microsoft.Data.SqlClient;
using Quan_Ly_Shop_Online.Data;
using Quan_Ly_Shop_Online.Events;
using Quan_Ly_Shop_Online.Helpers;
using Quan_Ly_Shop_Online.Models;
using System.Data;
using System.Diagnostics;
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

        public List<OrderItemModel> GetDetails(string orderId) {
            List<OrderItemModel> result = new();
            const string query = """
                SELECT od.ProductId, pd.ProductName, pd.Category, pd.ImportPrice, pd.Price, pd.Stock, od.Quantity
                FROM OrderDetails od
                JOIN Products pd ON pd.Id = od.ProductId
                WHERE od.OrderId = @orderId;
                """;

            DataTable table = DatabaseHelper.ExecuteQuery(query, [new("@orderId", orderId)]);

            foreach (DataRow row in table.Rows) {
                Debug.WriteLine(row["Productid"]);
                result.Add(new OrderItemModel {
                    Product = new ProductModel() {
                        Id = row["ProductId"]?.ToString() ?? string.Empty,
                        ProductName = row["ProductName"]?.ToString() ?? String.Empty,
                        Category = row["Category"]?.ToString() ?? String.Empty,
                        ImportPrice = Convert.ToInt32(row["ImportPrice"]),
                        Price = Convert.ToInt32(row["Price"]),
                        Stock = Convert.ToInt32(row["Stock"])
                    },
                    Quantity = Convert.ToInt32(row["Quantity"])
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
            bool result = DatabaseHelper.ExecuteTransaction((connection, transaction) => {
                RestoreStockForOrder(id, connection, transaction);

                const string deleteDetailsSql = """
                    DELETE FROM OrderDetails
                    WHERE OrderId = @orderId;
                    """;
                using (var deleteDetailsCmd = new SqlCommand(deleteDetailsSql, connection, transaction)) {
                    deleteDetailsCmd.Parameters.Add(new("@OrderId", id));
                    deleteDetailsCmd.ExecuteNonQuery();
                }

                const string deleteOrderSql = """
                    DELETE FROM Orders
                    WHERE Id = @orderId;
                    """;
                using (var deleteOrderCmd = new SqlCommand(deleteOrderSql, connection, transaction)) {
                    deleteOrderCmd.Parameters.Add(new("@OrderId", id));
                    deleteOrderCmd.ExecuteNonQuery();
                }

                return true;
            });

            if (result) {
                ShopEvents.NotifyOrdersChanged();
                ShopEvents.NotifyProductsChanged();
            }
            return result;
        }

        private static void RestoreStockForOrder(string orderId, SqlConnection connection, SqlTransaction transaction) {
            const string selectDetailsSql = """
                            SELECT ProductId, Quantity
                            FROM OrderDetails
                            WHERE OrderId = @orderId;
                          """;
            var items = new List<(string ProductId, int Quantity)>();
            using (var selectCommand = new SqlCommand(selectDetailsSql, connection, transaction)) {
                selectCommand.Parameters.Add(new("@orderId", orderId));
                using var reader = selectCommand.ExecuteReader();
                while (reader.Read()) {
                    items.Add((reader.GetString(0), reader.GetInt32(1)));
                }
            }

            const string restoreStockSql = """
                            UPDATE Products
                            SET Stock = Stock + @quantity
                            WHERE Id = @productId;
                          """;
            foreach (var (productId, quantity) in items) {
                using var restoreCmd = new SqlCommand(restoreStockSql, connection, transaction);
                restoreCmd.Parameters.AddRange([
                    new("@quantity", quantity),
                    new("@productId", productId)
                ]);  
                restoreCmd.ExecuteNonQuery();
            }
        }
    }
}
