namespace Quan_Ly_Shop_Online.Models;

public static class UserRoles {
    public const string Admin = "Admin";
    public const string Staff = "Staff";

    public static string DisplayName(string role) => role switch {
        Admin => "Chủ",
        Staff => "Nhân viên",
        _ => role
    };
}
