namespace SaleConnect.Core.Constants;

/// <summary>Các vai trò trong hệ thống.</summary>
public static class Roles
{
    public const string Admin = "Admin";       // Quản trị: toàn quyền, quản lý tài khoản
    public const string Manager = "Manager";   // Trưởng phòng KD: xem tất cả, phân công
    public const string Sales = "Sales";       // Nhân viên KD: chỉ thấy dữ liệu của mình

    public const string AdminOrManager = Admin + "," + Manager;

    public static string GetDisplayName(string role) => role switch
    {
        Admin => "Quản trị viên",
        Manager => "Trưởng phòng kinh doanh",
        Sales => "Nhân viên kinh doanh",
        _ => role
    };
}
