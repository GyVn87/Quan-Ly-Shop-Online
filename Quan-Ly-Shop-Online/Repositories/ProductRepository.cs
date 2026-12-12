using Microsoft.Data.SqlClient;
using Quan_Ly_Shop_Online.Data;
using Quan_Ly_Shop_Online.Events;
using Quan_Ly_Shop_Online.Models;
using System.Data;

namespace Quan_Ly_Shop_Online.Repositories {
    public class ProductRepository {
        // Methods
        public List<ProductModel> GetAll() {
            List<ProductModel> result = new();
            const string query = """
                SELECT Id, ProductName, Category, ImportPrice, Price, Stock
                FROM Products
                """;
        
            DataTable table = DatabaseHelper.ExecuteQuery(query);

            foreach (DataRow row in table.Rows) {
                result.Add(new ProductModel {
                    Id = row["Id"]?.ToString() ?? String.Empty,
                    ProductName = row["ProductName"]?.ToString() ?? String.Empty,
                    Category = row["Category"]?.ToString() ?? String.Empty,
                    ImportPrice = Convert.ToInt32(row["ImportPrice"]),
                    Price = Convert.ToInt32(row["Price"]),
                    Stock = Convert.ToInt32(row["Stock"])
                });
            }

            return result;
        }

        public string Add(ProductModel addedProduct) {
            const string query = """
                INSERT INTO Products (ProductName, Category, ImportPrice, Price, Stock)
                OUTPUT INSERTED.Id
                VALUES (@productName, @category, @importPrice, @price, @stock);
                """;
            SqlParameter[] queryParameters = [
                new("@productName", addedProduct.ProductName),
                new("@category", addedProduct.Category),
                new("@importPrice", addedProduct.ImportPrice),
                new("@price", addedProduct.Price),
                new("@stock", addedProduct.Stock)
            ];

            object? result = DatabaseHelper.ExecuteScalar(query, queryParameters);
            string newProductId = result?.ToString() ?? String.Empty;

            addedProduct.Id = newProductId;
            ShopEvents.NotifyProductsChanged();
            return newProductId;
        }

        public bool Update(string id, ProductModel updatedProduct) {
            const string query = """
                UPDATE Products
                SET ProductName = @productName,
                    Category = @category,
                    ImportPrice = @importPrice,
                    Price = @price,
                    Stock = @stock
                WHERE Id = @id
                """;
            SqlParameter[] queryParameters = [
                new("@id", id),
                new("@productName", updatedProduct.ProductName),
                new("@category", updatedProduct.Category),
                new("@importPrice", updatedProduct.ImportPrice),
                new("@price", updatedProduct.Price),
                new("@stock", updatedProduct.Stock)
            ];

            bool isSuccess = DatabaseHelper.ExecuteNonQuery(query, queryParameters) > 0;
            if (isSuccess)
                ShopEvents.NotifyProductsChanged();
            return isSuccess;
        }

        public bool Delete(string id) {
            const string query = """
                DELETE FROM Products
                WHERE Id = @id
                """;
            SqlParameter[] queryParameters = [
                new("@id", id)
            ];

            bool isSuccess = DatabaseHelper.ExecuteNonQuery(query, queryParameters) > 0;
            if (isSuccess)
                ShopEvents.NotifyProductsChanged();
            return isSuccess;
        }

        public void RestoreStock(string productId, int quantity, SqlConnection connection, SqlTransaction transaction) {
            if (quantity == 0)
                return;
            if (quantity < 0)
                throw new InvalidOperationException($"Lỗi: Số lượng cộng là âm");

            int affectedRows = 0;
            const string query = """
                UPDATE Products
                SET Stock = Stock + @quantity
                WHERE Id = @productId;
                """;
            using (var restoreCmd = new SqlCommand(query, connection, transaction)) {
                restoreCmd.Parameters.AddRange([
                    new("@quantity", quantity),
                    new("@productId", productId)
                ]);
                affectedRows = restoreCmd.ExecuteNonQuery();
            }
            
            if (affectedRows == 0)
                throw new InvalidOperationException($"Lỗi: Không tìm thấy sản phẩm cần cộng");

        }

        public void DeduceStock(string productId, int quantity, SqlConnection connection, SqlTransaction transaction) {
            if (quantity == 0)
                return;
            if (quantity < 0)
                throw new InvalidOperationException($"Lỗi: Số lượng trừ là âm");

            int affectedRows = 0;
            const string query = """
                UPDATE Products
                SET Stock = Stock - @quantity
                WHERE Id = @productId AND Stock >= @quantity;
                """;
            using (var deduceCmd = new SqlCommand(query, connection, transaction)) {
                deduceCmd.Parameters.AddRange([
                    new("@quantity", quantity),
                    new("@productId", productId)
                ]);
                affectedRows = deduceCmd.ExecuteNonQuery();
            }

            if (affectedRows == 0)
                throw new InvalidOperationException($"Lỗi: Không tìm thấy sản phẩm cần trừ kho, hoặc số lượng tồn kho ít hơn số lượng cần trừ");
        }
    }
}
