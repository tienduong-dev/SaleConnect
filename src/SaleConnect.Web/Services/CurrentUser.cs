using System.Security.Claims;
using SaleConnect.Core.Constants;
using SaleConnect.Infrastructure.Identity;

namespace SaleConnect.Web.Services;

/// <summary>Thông tin người dùng đang đăng nhập + quy tắc phân quyền dữ liệu.</summary>
public interface ICurrentUser
{
    string Id { get; }
    string FullName { get; }
    bool IsAdmin { get; }
    /// <summary>Admin và Trưởng phòng xem được dữ liệu của mọi nhân viên.</summary>
    bool CanViewAll { get; }
    /// <summary>Giá trị truyền vào Specification: null = không lọc, còn lại = chỉ dữ liệu của mình.</summary>
    string? OwnerFilter { get; }
    bool CanAccess(string? ownerUserId);
}

public class CurrentUser : ICurrentUser
{
    private readonly ClaimsPrincipal _user;

    public CurrentUser(IHttpContextAccessor accessor)
    {
        _user = accessor.HttpContext?.User ?? new ClaimsPrincipal();
    }

    public string Id => _user.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    public string FullName => _user.FindFirstValue(AppClaimsPrincipalFactory.FullNameClaim) ?? _user.Identity?.Name ?? "";
    public bool IsAdmin => _user.IsInRole(Roles.Admin);
    public bool CanViewAll => _user.IsInRole(Roles.Admin) || _user.IsInRole(Roles.Manager);
    public string? OwnerFilter => CanViewAll ? null : Id;
    public bool CanAccess(string? ownerUserId) => CanViewAll || ownerUserId == Id;
}
