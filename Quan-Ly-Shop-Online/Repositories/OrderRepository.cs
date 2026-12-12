using Microsoft.Data.SqlClient;
using Quan_Ly_Shop_Online.Data;
using Quan_Ly_Shop_Online.Events;
using Quan_Ly_Shop_Online.Helpers;
using Quan_Ly_Shop_Online.Models;
using System.Data;
using System.Diagnostics;
using System.Transactions;
using static Quan_Ly_Shop_Online.Models.OrderModel;

namespace Quan_Ly_Shop_Online.Repositories {
    public class OrderRepository {
        private readonly ProductRepository _productRepository;

        public OrderRepository(ProductRepository productRepository) {
            _productRepository = productRepository;
        }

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

                foreach (OrderItemModel item in detailsList) {
                    InsertNewOrderDetail(newOrderId, item, connection, transaction);
                    if (status != OrderStatus.Cancelled)
                        _productRepository.DeduceStock(item.ProductId, item.Quantity, connection, transaction);
                }

                return newOrderId;
            });

            ShopEvents.NotifyOrdersChanged();
            ShopEvents.NotifyProductsChanged();
            return newOrderId;
        }

        public bool Update(string orderId, OrderModel updatedOrder, List<OrderItemModel> updatedDetails) {
            bool result = DatabaseHelper.ExecuteTransaction((connection, transaction) => {
                var (previousStatus, previousDetailDetails) = LoadCurrentOrderSnapshot(orderId, connection, transaction);

                var oldReserved = BuildItemsDictionary(previousStatus, previousDetailDetails);
                var newReserved = BuildItemsDictionary(updatedOrder.Status, updatedDetails);
                var allProductIds = oldReserved.Keys.Union(newReserved.Keys);

                foreach (string productId in allProductIds) {
                    oldReserved.TryGetValue(productId, out int oldQuantity);
                    newReserved.TryGetValue(productId, out int newQuantity);

                    int delta = oldQuantity - newQuantity;
                    if (delta > 0)
                        _productRepository.RestoreStock(productId, delta, connection, transaction);
                    else if (delta < 0)
                        _productRepository.DeduceStock(productId, -delta, connection, transaction);
                };

                ReplaceOrderDetails(orderId, updatedDetails, connection, transaction);
                UpdateOrderInformation(orderId, updatedOrder, connection, transaction);

                return true;
            });

            if (result) {
                ShopEvents.NotifyOrdersChanged();
                ShopEvents.NotifyProductsChanged();
            }
            return result;
        }

        public bool Delete(OrderModel order) {
            bool result = DatabaseHelper.ExecuteTransaction((connection, transaction) => {
                if (order.Status != OrderStatus.Cancelled)
                    RestoreStockForOrder(order.Id, connection, transaction);

                const string deleteDetailsSql = """
                    DELETE FROM OrderDetails
                    WHERE OrderId = @orderId;
                    """;
                using (var deleteDetailsCmd = new SqlCommand(deleteDetailsSql, connection, transaction)) {
                    deleteDetailsCmd.Parameters.Add(new("@OrderId", order.Id));
                    deleteDetailsCmd.ExecuteNonQuery();
                }

                const string deleteOrderSql = """
                    DELETE FROM Orders
                    WHERE Id = @orderId;
                    """;
                using (var deleteOrderCmd = new SqlCommand(deleteOrderSql, connection, transaction)) {
                    deleteOrderCmd.Parameters.Add(new("@OrderId", order.Id));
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

        private bool UpdateOrderInformation(string id, OrderModel updatedOrder, SqlConnection connection, SqlTransaction transaction) {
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

            bool isSuccess;
            using (var updateCmd = new SqlCommand(query, connection, transaction)) {
                updateCmd.Parameters.AddRange(queryParameters);
                isSuccess = updateCmd.ExecuteNonQuery() > 0;
            }
            return isSuccess;
        }

        private void InsertNewOrderDetail(string orderId, OrderItemModel detail, SqlConnection connection, SqlTransaction transaction) {
            const string insertDetailQuery = """
                INSERT INTO OrderDetails (OrderId, ProductId, Quantity)
                VALUES (@orderId, @productId, @quantity);
                """;
            using var insertDetailCommand = new SqlCommand(insertDetailQuery, connection, transaction);
            insertDetailCommand.Parameters.AddRange([
                new("@orderId", orderId),
                new("@productId", detail.ProductId),
                new("@quantity", detail.Quantity),
            ]);
            int affectedRows = insertDetailCommand.ExecuteNonQuery();
            if (affectedRows == 0)
                throw new InvalidOperationException($"Xảy ra lỗi khi thêm chi tiết đơn hàng cho đơn hàng {orderId} và sản phẩm {detail.ProductId}");
        }

        private void ReplaceOrderDetails(string orderId, List<OrderItemModel> newDetails, SqlConnection connection, SqlTransaction transaction) {
            const string deleteQuery = """
                DELETE FROM OrderDetails
                WHERE OrderId = @orderId;
                """;
            using (var deleteCmd = new SqlCommand(deleteQuery, connection, transaction)) {
                deleteCmd.Parameters.Add(new("@orderId", orderId));
                deleteCmd.ExecuteNonQuery();
            }
            foreach (OrderItemModel detail in newDetails)
                InsertNewOrderDetail(orderId, detail, connection, transaction);
        }

        private (OrderStatus status, List<(string ProductId, int Quantity)> details) LoadCurrentOrderSnapshot(string orderId, SqlConnection connection, SqlTransaction transaction) {
            OrderStatus status; 
            const string getCurrentOrderQuery = """
                SELECT Status
                FROM Orders
                WHERE Id = @orderId;
                """;
            using (var getCurrentOrderCmd = new SqlCommand(getCurrentOrderQuery, connection, transaction)) {
                getCurrentOrderCmd.Parameters.Add(new("@orderId", orderId));
                object? rawStatus = getCurrentOrderCmd.ExecuteScalar();
                if (rawStatus is null)
                    throw new InvalidOperationException($"Không tìm thấy đơn hàng {orderId}");
                status = (OrderStatus)rawStatus;
            };

            var details = GetOrderDetail(orderId, connection, transaction);
            return (status, details);
        }

        private void RestoreStockForOrder(string orderId, SqlConnection connection, SqlTransaction transaction) {
            var items = GetOrderDetail(orderId, connection, transaction);
            foreach (var (productId, quantity) in items)
                _productRepository.RestoreStock(productId, quantity, connection, transaction);
        }

        private List<(string ProductId, int Quantity)> GetOrderDetail(string orderId, SqlConnection connection, SqlTransaction transaction) {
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
            return items;
        }

        private Dictionary<string, int> BuildItemsDictionary(OrderStatus status, List<(string ProductId, int Quantity)> details) {
            Dictionary<string, int> items = new();
            if (status != OrderStatus.Cancelled) {
                foreach (var detail in details) 
                    items.Add(detail.ProductId, detail.Quantity);
            }
            return items;
        }
        
        private Dictionary<string, int> BuildItemsDictionary(OrderStatus status, List<OrderItemModel> details) {
            Dictionary<string, int> items = new();
            if (status != OrderStatus.Cancelled) {
                foreach (var detail in details) 
                    items.Add(detail.ProductId, detail.Quantity);
            }
            return items;
        }
    }
}
