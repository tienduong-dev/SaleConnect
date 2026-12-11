using System.Security.Claims;
using SaleConnect.Core.Constants;

namespace SaleConnect.PublicApi.Auth;

/// <summary>
/// Người gọi API (lấy từ JWT) và quy tắc phân quyền dữ liệu – cùng quy tắc với bản web:
/// Admin/Trưởng phòng xem tất cả, nhân viên chỉ xem dữ liệu được giao.
/// </summary>
public interface IApiCurrentUser
{
    string Id { get; }
    bool CanViewAll { get; }
    string? OwnerFilter { get; }
    bool CanAccess(string? ownerUserId);
}

public class ApiCurrentUser : IApiCurrentUser
{
    private readonly ClaimsPrincipal _user;

    public ApiCurrentUser(IHttpContextAccessor accessor) => _user = accessor.HttpContext?.User ?? new ClaimsPrincipal();

    public string Id => _user.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    public bool CanViewAll => _user.IsInRole(Roles.Admin) || _user.IsInRole(Roles.Manager);
    public string? OwnerFilter => CanViewAll ? null : Id;
    public bool CanAccess(string? ownerUserId) => CanViewAll || ownerUserId == Id;
}
