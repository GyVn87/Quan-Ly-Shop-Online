using Microsoft.Data.SqlClient;
using Quan_Ly_Shop_Online.Data;
using Quan_Ly_Shop_Online.Events;
using Quan_Ly_Shop_Online.Models;
using Quan_Ly_Shop_Online.Services;
using System.Data;
using System.Text.Json;

namespace Quan_Ly_Shop_Online.Repositories {
    public class ProductRepository {
        public List<ProductModel> GetAll() {
            const string query = "SELECT Id, ProductName, Category, ImportPrice, Price, Stock, ProductImage FROM Products";
            DataTable table = DatabaseHelper.ExecuteQuery(query);
            List<ProductModel> result = [];
            foreach (DataRow row in table.Rows) {
                result.Add(new ProductModel {
                    Id = row["Id"]?.ToString() ?? string.Empty,
                    ProductName = row["ProductName"]?.ToString() ?? string.Empty,
                    Category = row["Category"]?.ToString() ?? string.Empty,
                    ImportPrice = Convert.ToInt32(row["ImportPrice"]),
                    Price = Convert.ToInt32(row["Price"]),
                    Stock = Convert.ToInt32(row["Stock"]),
                    ProductImage = row.IsNull("ProductImage") ? null : row["ProductImage"].ToString()
                });
            }
            return result;
        }

        public string Add(ProductModel product, IReadOnlyCollection<string>? imagePaths = null) {
            List<string> createdPaths = [];
            string? imageValue = null;
            string id;
            try {
                id = DatabaseHelper.ExecuteTransaction((connection, transaction) => {
                    const string query = """
                        INSERT INTO Products (ProductName, Category, ImportPrice, Price, Stock)
                        OUTPUT INSERTED.Id
                        VALUES (@productName, @category, @importPrice, @price, @stock);
                        """;
                    using var command = new SqlCommand(query, connection, transaction);
                    command.Parameters.AddRange(GetParameters(product));
                    string newId = command.ExecuteScalar()?.ToString()
                        ?? throw new InvalidOperationException("Không thể lấy mã sản phẩm mới.");
                    var savedPaths = ProductImageStorage.CopyImages(newId, imagePaths ?? [], createdPaths);
                    imageValue = savedPaths.Count == 0 ? null : JsonSerializer.Serialize(savedPaths);
                    using var imageCommand = new SqlCommand("UPDATE Products SET ProductImage = @images WHERE Id = @id", connection, transaction);
                    imageCommand.Parameters.AddWithValue("@id", newId);
                    imageCommand.Parameters.Add("@images", SqlDbType.NVarChar, 2000).Value = (object?)imageValue ?? DBNull.Value;
                    imageCommand.ExecuteNonQuery();
                    return newId;
                });
            }
            catch {
                ProductImageStorage.DeleteImages(createdPaths);
                throw;
            }
            product.Id = id;
            product.ProductImage = imageValue;
            ShopEvents.NotifyProductsChanged();
            return id;
        }

        public bool Update(string id, ProductModel product, IReadOnlyCollection<string>? imagePaths = null) {
            List<string> createdPaths = [];
            List<string> oldPaths = [];
            string? imageValue = null;
            bool success;
            try {
                success = DatabaseHelper.ExecuteTransaction((connection, transaction) => {
                    using var readCommand = new SqlCommand("SELECT ProductImage FROM Products WITH (UPDLOCK) WHERE Id = @id", connection, transaction);
                    readCommand.Parameters.AddWithValue("@id", id);
                    object? previous = readCommand.ExecuteScalar();
                    if (previous == null)
                        return false;
                    imageValue = previous == DBNull.Value ? null : previous.ToString();
                    if (imagePaths != null) {
                        oldPaths = ProductImageStorage.ReadPaths(imageValue);
                        var savedPaths = ProductImageStorage.CopyImages(id, imagePaths, createdPaths);
                        imageValue = savedPaths.Count == 0 ? null : JsonSerializer.Serialize(savedPaths);
                    }
                    const string query = """
                        UPDATE Products SET ProductName = @productName, Category = @category,
                            ImportPrice = @importPrice, Price = @price, Stock = @stock, ProductImage = @images
                        WHERE Id = @id
                        """;
                    using var command = new SqlCommand(query, connection, transaction);
                    command.Parameters.AddRange(GetParameters(product));
                    command.Parameters.AddWithValue("@id", id);
                    command.Parameters.Add("@images", SqlDbType.NVarChar, 2000).Value = (object?)imageValue ?? DBNull.Value;
                    return command.ExecuteNonQuery() > 0;
                });
            }
            catch {
                ProductImageStorage.DeleteImages(createdPaths);
                throw;
            }
            if (success) {
                ProductImageStorage.DeleteImages(oldPaths);
                product.ProductImage = imageValue;
                ShopEvents.NotifyProductsChanged();
            }
            return success;
        }

        public bool Delete(string id) {
            List<string> paths = [];
            bool success = DatabaseHelper.ExecuteTransaction((connection, transaction) => {
                using var command = new SqlCommand("DELETE FROM Products OUTPUT DELETED.ProductImage WHERE Id = @id", connection, transaction);
                command.Parameters.AddWithValue("@id", id);
                object? result = command.ExecuteScalar();
                if (result == null)
                    return false;
                paths = ProductImageStorage.ReadPaths(result == DBNull.Value ? null : result.ToString());
                return true;
            });
            if (success) {
                ProductImageStorage.DeleteImages(paths);
                ShopEvents.NotifyProductsChanged();
            }
            return success;
        }

        private static SqlParameter[] GetParameters(ProductModel product) => [
            new("@productName", product.ProductName),
            new("@category", product.Category),
            new("@importPrice", product.ImportPrice),
            new("@price", product.Price),
            new("@stock", product.Stock)
        ];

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
