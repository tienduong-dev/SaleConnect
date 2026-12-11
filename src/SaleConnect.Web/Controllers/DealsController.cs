using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SaleConnect.Core.Constants;
using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;
using SaleConnect.Core.Exceptions;
using SaleConnect.Core.Interfaces;
using SaleConnect.Core.Specifications;
using SaleConnect.Web.Infrastructure;
using SaleConnect.Web.Services;
using SaleConnect.Web.ViewModels;

namespace SaleConnect.Web.Controllers;

[Authorize]
public class DealsController : Controller
{
    private readonly IRepository<Deal> _deals;
    private readonly IRepository<Customer> _customers;
    private readonly IRepository<Activity> _activities;
    private readonly IRepository<Quote> _quotes;
    private readonly ICurrentUser _currentUser;
    private readonly IUserLookupService _users;
    private readonly ExcelExportService _excel;

    public DealsController(IRepository<Deal> deals, IRepository<Customer> customers, IRepository<Activity> activities,
        IRepository<Quote> quotes, ICurrentUser currentUser, IUserLookupService users, ExcelExportService excel)
    {
        _excel = excel;
        _quotes = quotes;
        _deals = deals;
        _customers = customers;
        _activities = activities;
        _currentUser = currentUser;
        _users = users;
    }

    /// <summary>Bảng Kanban: mỗi cột là một giai đoạn. Cơ hội đã đóng chỉ hiện trong 30 ngày gần nhất.</summary>
    public async Task<IActionResult> Index(string? search, string? ownerId)
    {
        var owner = _currentUser.CanViewAll ? (string.IsNullOrEmpty(ownerId) ? null : ownerId) : _currentUser.Id;
        var deals = await _deals.ListAsync(new DealsBoardSpec(owner, DateTime.Now.AddDays(-30), search));
        var names = await _users.GetNameMapAsync();

        var columns = Enum.GetValues<DealStage>().Select(stage => new DealColumnViewModel
        {
            Stage = stage,
            Cards = deals.Where(d => d.Stage == stage).Select(d => new DealCardViewModel
            {
                Id = d.Id, Title = d.Title, CustomerId = d.CustomerId, CustomerName = d.Customer?.Name ?? "",
                Value = d.Value, ExpectedCloseDate = d.ExpectedCloseDate, IsClosed = d.IsClosed,
                OwnerName = d.OwnerUserId != null && names.TryGetValue(d.OwnerUserId, out var n) ? n : "Chưa phân công"
            }).ToList()
        }).ToList();

        return View(new DealBoardViewModel
        {
            Search = search, OwnerId = ownerId, Columns = columns,
            CanFilterOwner = _currentUser.CanViewAll,
            Owners = await _users.GetAssigneeOptionsAsync(ownerId)
        });
    }

    /// <summary>Xuất toàn bộ cơ hội (cả đã đóng) mà người dùng được xem.</summary>
    public async Task<IActionResult> Export(string? ownerId)
    {
        var owner = _currentUser.CanViewAll ? (string.IsNullOrEmpty(ownerId) ? null : ownerId) : _currentUser.Id;
        var deals = (await _deals.ListAsync(new DealsForStatsSpec(owner)))
            .OrderBy(d => d.IsClosed).ThenBy(d => d.Stage).ThenByDescending(d => d.Value).ToList();
        var bytes = _excel.Deals(deals, await _users.GetNameMapAsync());
        return File(bytes, ExcelExportService.ContentType, $"CoHoi_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
    }

    public async Task<IActionResult> Details(int id)
    {
        var deal = await GetAccessibleAsync(id);
        if (deal == null) return NotFound();
        return View(new DealDetailsViewModel
        {
            Deal = deal,
            OwnerName = await _users.GetNameAsync(deal.OwnerUserId),
            Activities = await _activities.ListAsync(new ActivitiesOfDealSpec(id)),
            Quotes = await _quotes.ListAsync(new QuotesOfDealSpec(id)),
            UserNames = await _users.GetNameMapAsync()
        });
    }

    public async Task<IActionResult> Create(int? customerId)
    {
        var vm = new DealFormViewModel
        {
            CustomerId = customerId ?? 0,
            ExpectedCloseDate = DateTime.Today.AddDays(30),
            OwnerUserId = _currentUser.CanViewAll ? null : _currentUser.Id
        };
        return await FormView(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Create(DealFormViewModel vm)
    {
        if (!ModelState.IsValid) return await FormView(vm);

        // Thêm cơ hội thông qua Customer (aggregate root)
        var customer = await _customers.GetByIdAsync(vm.CustomerId);
        if (customer == null || !_currentUser.CanAccess(customer.OwnerUserId))
        {
            ModelState.AddModelError(nameof(vm.CustomerId), "Khách hàng không hợp lệ.");
            return await FormView(vm);
        }

        try
        {
            var owner = _currentUser.CanViewAll ? NullIfEmpty(vm.OwnerUserId) : _currentUser.Id;
            var deal = customer.AddDeal(vm.Title, vm.Value, vm.ExpectedCloseDate, owner);
            await _customers.UpdateAsync(customer);
            this.Success($"Đã tạo cơ hội \"{deal.Title}\".");
            return RedirectToAction(nameof(Details), new { id = deal.Id });
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return await FormView(vm);
        }
    }

    public async Task<IActionResult> Edit(int id)
    {
        var d = await GetAccessibleAsync(id);
        if (d == null) return NotFound();
        return await FormView(new DealFormViewModel
        {
            Id = d.Id, Title = d.Title, CustomerId = d.CustomerId, Value = d.Value,
            ExpectedCloseDate = d.ExpectedCloseDate, OwnerUserId = d.OwnerUserId
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, DealFormViewModel vm)
    {
        var d = await GetAccessibleAsync(id);
        if (d == null) return NotFound();
        ModelState.Remove(nameof(vm.CustomerId)); // không cho đổi khách hàng khi sửa
        if (!ModelState.IsValid) return await FormView(vm);

        try
        {
            d.UpdateInfo(vm.Title, vm.Value, vm.ExpectedCloseDate);
            if (_currentUser.CanViewAll) d.ChangeOwner(NullIfEmpty(vm.OwnerUserId));
            await _deals.UpdateAsync(d);
            this.Success("Đã cập nhật cơ hội.");
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return await FormView(vm);
        }
    }

    /// <summary>Chuyển giai đoạn. Gọi từ Kanban (AJAX, kéo thả) hoặc từ form ở trang chi tiết.</summary>
    [HttpPost]
    public async Task<IActionResult> Move(int id, DealStage stage)
    {
        var d = await GetAccessibleAsync(id);
        if (d == null) return NotFound();

        d.MoveTo(stage);
        await _deals.UpdateAsync(d);

        if (IsAjax()) return Json(new { ok = true, stage = stage.ToString(), stageName = stage.GetDisplayName() });
        this.Success($"Đã chuyển sang \"{stage.GetDisplayName()}\".");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> MarkLost(int id, string reason, string? returnUrl)
    {
        var d = await GetAccessibleAsync(id);
        if (d == null) return NotFound();
        d.MarkLost(reason);
        await _deals.UpdateAsync(d);
        this.Success("Đã đánh dấu cơ hội thất bại.");
        return LocalRedirectOr(returnUrl, nameof(Details), id);
    }

    [HttpPost]
    public async Task<IActionResult> Reopen(int id)
    {
        var d = await GetAccessibleAsync(id);
        if (d == null) return NotFound();
        d.Reopen();
        await _deals.UpdateAsync(d);
        this.Success("Đã mở lại cơ hội.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, Authorize(Roles = Roles.AdminOrManager)]
    public async Task<IActionResult> Delete(int id)
    {
        var d = await _deals.GetByIdAsync(id);
        if (d == null) return NotFound();

        // Quan hệ Activity -> Deal là NoAction nên phải xoá hoạt động trước
        foreach (var a in await _activities.ListAsync(new ActivitiesOfDealSpec(id)))
            await _activities.DeleteAsync(a);
        await _deals.DeleteAsync(d);

        this.Success($"Đã xoá cơ hội \"{d.Title}\".");
        return RedirectToAction(nameof(Index));
    }

    private async Task<Deal?> GetAccessibleAsync(int id)
    {
        var d = await _deals.FirstOrDefaultAsync(new DealWithCustomerSpec(id));
        return d != null && _currentUser.CanAccess(d.OwnerUserId) ? d : null;
    }

    private async Task<IActionResult> FormView(DealFormViewModel vm)
    {
        var customers = await _customers.ListAsync(new CustomersOfOwnerSpec(_currentUser.OwnerFilter));
        vm.Customers = customers.Select(c => new SelectListItem(c.Name, c.Id.ToString(), c.Id == vm.CustomerId)).ToList();
        vm.Customers.Insert(0, new SelectListItem("— Chọn khách hàng —", "0"));
        vm.Owners = await _users.GetAssigneeOptionsAsync(vm.OwnerUserId);
        return View("Form", vm);
    }

    private IActionResult LocalRedirectOr(string? returnUrl, string action, int id)
        => !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? Redirect(returnUrl)
            : RedirectToAction(action, new { id });

    private bool IsAjax() => Request.Headers.XRequestedWith == "XMLHttpRequest";
    private static string? NullIfEmpty(string? s) => string.IsNullOrWhiteSpace(s) ? null : s;
}
