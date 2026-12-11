using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SaleConnect.Core.Constants;
using SaleConnect.Infrastructure.Identity;
using SaleConnect.Web.Infrastructure;
using SaleConnect.Web.Services;
using SaleConnect.Web.ViewModels;

namespace SaleConnect.Web.Controllers;

/// <summary>Quản lý tài khoản nhân viên – chỉ Admin.</summary>
[Authorize(Roles = Roles.Admin)]
public class UsersController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ICurrentUser _currentUser;

    public UsersController(UserManager<ApplicationUser> userManager, ICurrentUser currentUser)
    {
        _userManager = userManager;
        _currentUser = currentUser;
    }

    public async Task<IActionResult> Index()
    {
        var users = await _userManager.Users.OrderBy(u => u.FullName).ToListAsync();
        var rows = new List<UserRowViewModel>();
        foreach (var u in users)
        {
            var role = (await _userManager.GetRolesAsync(u)).FirstOrDefault() ?? "";
            rows.Add(new UserRowViewModel(u.Id, u.FullName, u.Email ?? "", role, u.IsActive));
        }
        return View(rows);
    }

    public IActionResult Create() => View(new CreateUserViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(CreateUserViewModel vm)
    {
        if (vm.Role is not (Roles.Admin or Roles.Manager or Roles.Sales))
            ModelState.AddModelError(nameof(vm.Role), "Vai trò không hợp lệ.");
        if (!ModelState.IsValid) return View(vm);

        var user = new ApplicationUser { UserName = vm.Email, Email = vm.Email, FullName = vm.FullName, EmailConfirmed = true };
        var result = await _userManager.CreateAsync(user, vm.Password);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) ModelState.AddModelError("", e.Description);
            return View(vm);
        }
        await _userManager.AddToRoleAsync(user, vm.Role);
        this.Success($"Đã tạo tài khoản cho {vm.FullName}.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ToggleActive(string id)
    {
        if (id == _currentUser.Id)
        {
            this.Error("Không thể tự khoá tài khoản của mình.");
            return RedirectToAction(nameof(Index));
        }
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        user.IsActive = !user.IsActive;
        await _userManager.UpdateAsync(user);
        await _userManager.UpdateSecurityStampAsync(user); // phiên đăng nhập cũ sẽ bị huỷ ở lần kiểm tra kế tiếp
        this.Success(user.IsActive ? $"Đã mở khoá {user.FullName}." : $"Đã khoá {user.FullName}.");
        return RedirectToAction(nameof(Index));
    }
}
