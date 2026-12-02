using System.Data;
using System.Text;
using Microsoft.Data.SqlClient;
using Quan_Ly_Shop_Online.Data;
using Quan_Ly_Shop_Online.Helpers;
using Quan_Ly_Shop_Online.Models;

namespace Quan_Ly_Shop_Online.Repositories;

public class UserRepository {
    public UserModel? Authenticate(string username, string password) {
        const string query = """
            SELECT Id, Username, PasswordHash, Role
            FROM Users
            WHERE Username COLLATE Latin1_General_CS_AS = @username
            """;
        DataTable table = DatabaseHelper.ExecuteQuery(query, [new("@username", username)]);
        if (table.Rows.Count == 0)
            return null;

        DataRow row = table.Rows[0];
        string hash = row["PasswordHash"].ToString() ?? string.Empty;
        if (!PasswordHashHelper.VerifyPassword(password, hash))
            return null;

        // Only identity and role leave the authentication boundary.
        return ReadUser(row);
    }

    public void EnsureInitialAdmin() {
        DatabaseHelper.ExecuteTransaction((connection, transaction) => {
            using var count = new SqlCommand("SELECT COUNT(*) FROM Users WITH (UPDLOCK, HOLDLOCK)", connection, transaction);
            if (Convert.ToInt32(count.ExecuteScalar()) == 0) {
                using var insert = new SqlCommand("""
                    INSERT INTO Users (Username, PasswordHash, Role)
                    VALUES (@username, @passwordHash, @role)
                    """, connection, transaction);
                insert.Parameters.AddRange([
                    new SqlParameter("@username", "Admin"),
                    new SqlParameter("@passwordHash", PasswordHashHelper.HashPassword("123")),
                    new SqlParameter("@role", UserRoles.Admin)
                ]);
                insert.ExecuteNonQuery();
            }
            return true;
        });
    }

    public List<UserModel> GetAll(string actorId) => ExecuteAsAdmin(actorId, (connection, transaction) => {
        using var command = new SqlCommand("SELECT Id, Username, Role FROM Users ORDER BY UserNum", connection, transaction);
        using var reader = command.ExecuteReader();
        List<UserModel> users = [];
        while (reader.Read()) {
            users.Add(new UserModel {
                Id = reader.GetString(0),
                Username = reader.GetString(1),
                Role = reader.GetString(2)
            });
        }
        return users;
    });

    public string Add(string actorId, string username, string password, string role) {
        username = ValidateInput(username, password, role, requirePassword: true);
        string hash = PasswordHashHelper.HashPassword(password);
        return ExecuteAsAdmin(actorId, (connection, transaction) => {
            using var command = new SqlCommand("""
                INSERT INTO Users (Username, PasswordHash, Role)
                OUTPUT INSERTED.Id
                VALUES (@username, @passwordHash, @role)
                """, connection, transaction);
            command.Parameters.AddRange([
                new SqlParameter("@username", username),
                new SqlParameter("@passwordHash", hash),
                new SqlParameter("@role", role)
            ]);
            return (string)command.ExecuteScalar()!;
        });
    }

    public void Update(string actorId, string id, string username, string password, string role) {
        username = ValidateInput(username, password, role, requirePassword: false);
        string? hash = password.Length == 0 ? null : PasswordHashHelper.HashPassword(password);
        ExecuteAsAdmin(actorId, (connection, transaction) => {
            string previousRole = GetRole(connection, transaction, id);
            if (string.Equals(actorId, id, StringComparison.OrdinalIgnoreCase) && role != UserRoles.Admin)
                throw new InvalidOperationException("Bạn không thể tự hạ quyền tài khoản đang đăng nhập.");
            if (previousRole == UserRoles.Admin && role != UserRoles.Admin)
                EnsureAnotherAdmin(connection, transaction);

            using var command = new SqlCommand("""
                UPDATE Users SET Username = @username, Role = @role,
                    PasswordHash = COALESCE(@passwordHash, PasswordHash)
                WHERE Id = @id
                """, connection, transaction);
            command.Parameters.AddRange([
                new SqlParameter("@id", id),
                new SqlParameter("@username", username),
                new SqlParameter("@role", role),
                new SqlParameter("@passwordHash", SqlDbType.NVarChar, 255) { Value = (object?)hash ?? DBNull.Value }
            ]);
            return command.ExecuteNonQuery();
        });
    }

    public void Delete(string actorId, string id) {
        ExecuteAsAdmin(actorId, (connection, transaction) => {
            if (string.Equals(actorId, id, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Bạn không thể xóa tài khoản đang đăng nhập.");
            if (GetRole(connection, transaction, id) == UserRoles.Admin)
                EnsureAnotherAdmin(connection, transaction);

            using var command = new SqlCommand("DELETE FROM Users WHERE Id = @id", connection, transaction);
            command.Parameters.AddWithValue("@id", id);
            return command.ExecuteNonQuery();
        });
    }

    private static T ExecuteAsAdmin<T>(string actorId, Func<SqlConnection, SqlTransaction, T> action) {
        return DatabaseHelper.ExecuteTransaction((connection, transaction) => {
            using var command = new SqlCommand(
                "SELECT Role FROM Users WITH (UPDLOCK, HOLDLOCK) WHERE Id = @id", connection, transaction);
            command.Parameters.AddWithValue("@id", actorId);
            if (command.ExecuteScalar()?.ToString() != UserRoles.Admin)
                throw new UnauthorizedAccessException("Chỉ chủ cửa hàng mới có quyền quản lý nhân viên. Vui lòng đăng nhập lại.");
            return action(connection, transaction);
        });
    }

    private static string GetRole(SqlConnection connection, SqlTransaction transaction, string id) {
        using var command = new SqlCommand(
            "SELECT Role FROM Users WITH (UPDLOCK, HOLDLOCK) WHERE Id = @id", connection, transaction);
        command.Parameters.AddWithValue("@id", id);
        return command.ExecuteScalar()?.ToString()
            ?? throw new InvalidOperationException("Tài khoản không còn tồn tại. Vui lòng tải lại danh sách.");
    }

    private static void EnsureAnotherAdmin(SqlConnection connection, SqlTransaction transaction) {
        using var command = new SqlCommand(
            "SELECT COUNT(*) FROM Users WITH (UPDLOCK, HOLDLOCK) WHERE Role = @role", connection, transaction);
        command.Parameters.AddWithValue("@role", UserRoles.Admin);
        if (Convert.ToInt32(command.ExecuteScalar()) <= 1)
            throw new InvalidOperationException("Cửa hàng phải có ít nhất một tài khoản Chủ.");
    }

    private static string ValidateInput(string username, string password, string role, bool requirePassword) {
        username = username.Trim();
        if (username.Length is < 3 or > 50)
            throw new ArgumentException("Tên đăng nhập phải có từ 3 đến 50 ký tự.");
        if ((requirePassword || password.Length > 0) && password.Length < 3)
            throw new ArgumentException("Mật khẩu phải có ít nhất 3 ký tự.");
        // BCrypt stores at most 72 UTF-8 bytes; reject longer values instead of silently truncating.
        if (Encoding.UTF8.GetByteCount(password) > 72)
            throw new ArgumentException("Mật khẩu quá dài. Vui lòng dùng mật khẩu ngắn hơn.");
        if (role is not (UserRoles.Admin or UserRoles.Staff))
            throw new ArgumentException("Vui lòng chọn quyền Nhân viên hoặc Chủ.");
        return username;
    }

    private static UserModel ReadUser(DataRow row) => new() {
        Id = row["Id"].ToString() ?? string.Empty,
        Username = row["Username"].ToString() ?? string.Empty,
        Role = row["Role"].ToString() ?? string.Empty
    };
}
