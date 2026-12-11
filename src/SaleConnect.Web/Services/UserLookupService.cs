using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SaleConnect.Core.Constants;
using SaleConnect.Infrastructure.Identity;

namespace SaleConnect.Web.Services;

public record UserItem(string Id, string FullName, string Email);

/// <summary>Tra cứu tên nhân viên và tạo danh sách chọn người phụ trách.</summary>
public interface IUserLookupService
{
    Task<IReadOnlyDictionary<string, string>> GetNameMapAsync();
    Task<string> GetNameAsync(string? userId);
    Task<List<SelectListItem>> GetAssigneeOptionsAsync(string? selectedId, bool includeEmpty = true);
}

public class UserLookupService : IUserLookupService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private List<UserItem>? _cache; // cache trong phạm vi 1 request (Scoped)

    public UserLookupService(UserManager<ApplicationUser> userManager) => _userManager = userManager;

    private async Task<List<UserItem>> GetActiveUsersAsync()
    {
        if (_cache != null) return _cache;
        var salesAndManagers = (await _userManager.GetUsersInRoleAsync(Roles.Sales))
            .Concat(await _userManager.GetUsersInRoleAsync(Roles.Manager))
            .Select(u => u.Id).ToHashSet();

        _cache = await _userManager.Users
            .Where(u => u.IsActive && salesAndManagers.Contains(u.Id))
            .OrderBy(u => u.FullName)
            .Select(u => new UserItem(u.Id, u.FullName, u.Email ?? ""))
            .ToListAsync();
        return _cache;
    }

    public async Task<IReadOnlyDictionary<string, string>> GetNameMapAsync()
        => await _userManager.Users.ToDictionaryAsync(u => u.Id, u => u.FullName);

    public async Task<string> GetNameAsync(string? userId)
    {
        if (string.IsNullOrEmpty(userId)) return "Chưa phân công";
        var map = await GetNameMapAsync();
        return map.TryGetValue(userId, out var name) ? name : "(Không xác định)";
    }

    public async Task<List<SelectListItem>> GetAssigneeOptionsAsync(string? selectedId, bool includeEmpty = true)
    {
        var items = (await GetActiveUsersAsync())
            .Select(u => new SelectListItem(u.FullName, u.Id, u.Id == selectedId))
            .ToList();
        if (includeEmpty) items.Insert(0, new SelectListItem("— Chưa phân công —", ""));
        return items;
    }
}
