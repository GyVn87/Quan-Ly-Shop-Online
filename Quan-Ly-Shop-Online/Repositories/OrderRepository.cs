using Microsoft.Data.SqlClient;
using Quan_Ly_Shop_Online.Data;
using Quan_Ly_Shop_Online.Events;
using Quan_Ly_Shop_Online.Helpers;
using Quan_Ly_Shop_Online.Models;
using System.Data;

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

        public string Add(OrderModel addedOrder) {
            const string query = """
                INSERT INTO Orders (CustomerName, PurchaseDate, TotalPrice, Status)
                OUTPUT INSERTED.Id
                VALUES (@customerName, @purchaseDate, @totalPrice, @status);
                """;
            SqlParameter[] queryParameters = [
                new("@customerName", addedOrder.CustomerName),
                new("@purchaseDate", addedOrder.PurchaseDate),
                new("@totalPrice", addedOrder.TotalPrice),
                new("@status", (int)addedOrder.Status)
            ];

            object? result = DatabaseHelper.ExecuteScalar(query, queryParameters);
            string newOrderId = result?.ToString() ?? String.Empty;

            addedOrder.Id = newOrderId;
            ShopEvents.NotifyOrdersChanged();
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
