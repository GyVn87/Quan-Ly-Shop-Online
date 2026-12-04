using System.Data;
using Microsoft.Data.SqlClient;

namespace Quan_Ly_Shop_Online.Data {
    public static class DatabaseHelper {
        private static string _connectionString = string.Empty;
        private static string ConnectionString {
            get {
                if (string.IsNullOrWhiteSpace(_connectionString))
                    throw new ArgumentException("_connectionString cannot be empty.");
                return _connectionString;
            }
        }

        public static void Initialize(string? connectionString) {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("_connectionString cannot be empty.");
            _connectionString = connectionString;
        }

        internal static T ExecuteTransaction<T>(Func<SqlConnection, SqlTransaction, T> action) {
            using var connection = new SqlConnection(ConnectionString);
            connection.Open();
            using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
            try {
                T result = action(connection, transaction);
                transaction.Commit();
                return result;
            }
            catch {
                transaction.Rollback();
                throw;
            }
        }

        // Hàm truy vấn (Dùng cho SELECT) trả về kết quả là một DataTable
        public static DataTable ExecuteQuery(string query, SqlParameter[]? parameters = null) {
            using (SqlConnection conn = new SqlConnection(ConnectionString)) {
                using (SqlCommand cmd = new SqlCommand(query, conn)) {
                    if (parameters != null) 
                        cmd.Parameters.AddRange(parameters);
                    try {
                        using (SqlDataAdapter adapter = new SqlDataAdapter(cmd)) {
                            DataTable dt = new DataTable();
                            adapter.Fill(dt);
                            return dt;
                        }
                    }
                    catch (SqlException ex) {
                        System.Diagnostics.Debug.WriteLine($"[SQL ERROR] Câu lệnh: {query}");
                        System.Diagnostics.Debug.WriteLine($"[SQL ERROR] Chi tiết: {ex.Message}");
                        throw;
                    }
                }
            }
        }

        // Hàm truy vấn trả về một giá trị duy nhất của hàng và cột đầu tiên
        public static object? ExecuteScalar(string query, SqlParameter[]? parameters = null) {
            using (SqlConnection conn = new SqlConnection(ConnectionString)) {
                using (SqlCommand cmd = new SqlCommand(query, conn)) {
                    if (parameters != null) 
                        cmd.Parameters.AddRange(parameters);
                    try {
                        conn.Open();
                        return cmd.ExecuteScalar();
                    }
                    catch (SqlException ex) {
                        System.Diagnostics.Debug.WriteLine($"[SQL ERROR] Câu lệnh: {query}");
                        System.Diagnostics.Debug.WriteLine($"[SQL ERROR] Chi tiết: {ex.Message}");
                        throw;
                    } 
                }
            }
        }

        // Hàm thực thi (Dùng cho INSERT, UPDATE, DELETE)
        public static int ExecuteNonQuery(string query, SqlParameter[] parameters) {
            using (SqlConnection conn = new SqlConnection(ConnectionString)) {
                using (SqlCommand cmd = new SqlCommand(query, conn)) {
                    if (parameters != null)
                        cmd.Parameters.AddRange(parameters);
                    try {
                        conn.Open();
                        return cmd.ExecuteNonQuery();
                    }
                    catch (SqlException ex) {
                        System.Diagnostics.Debug.WriteLine($"[SQL ERROR] Câu lệnh: {query}");
                        System.Diagnostics.Debug.WriteLine($"[SQL ERROR] Chi tiết: {ex.Message}");
                        throw;
                    }
                }
            }
        }
    }
}

