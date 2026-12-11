using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaleConnect.Core.Entities;
using SaleConnect.Core.Interfaces;
using SaleConnect.Core.Specifications;
using SaleConnect.Web.Infrastructure;
using SaleConnect.Web.Services;
using SaleConnect.Web.ViewModels;

namespace SaleConnect.Web.Controllers;

[Authorize]
public class ActivitiesController : Controller
{
    private readonly IRepository<Activity> _activities;
    private readonly ICurrentUser _currentUser;

    public ActivitiesController(IRepository<Activity> activities, ICurrentUser currentUser)
    {
        _activities = activities;
        _currentUser = currentUser;
    }

    /// <summary>Danh sách công việc/lịch hẹn của tôi: pending | overdue | done.</summary>
    public async Task<IActionResult> Index(string filter = "pending")
    {
        var all = await _activities.ListAsync(new MyActivitiesSpec(_currentUser.Id));
        var items = filter switch
        {
            "overdue" => all.Where(a => a.IsOverdue).OrderBy(a => a.DueDate),
            "done" => all.Where(a => a.IsCompleted).OrderByDescending(a => a.CompletedAt),
            _ => all.Where(a => !a.IsCompleted).OrderBy(a => a.DueDate ?? DateTime.MaxValue)
        };

        return View(new ActivityListViewModel
        {
            Filter = filter,
            Items = items.Take(100).ToList(),
            PendingCount = all.Count(a => !a.IsCompleted),
            OverdueCount = all.Count(a => a.IsOverdue)
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create(ActivityFormViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            this.Error(string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
            return Back(vm.ReturnUrl);
        }

        var activity = new Activity(vm.Type, vm.Subject, vm.Description, vm.DueDate,
            vm.CustomerId, vm.LeadId, vm.DealId, _currentUser.Id);
        await _activities.AddAsync(activity);
        this.Success("Đã ghi nhận hoạt động.");
        return Back(vm.ReturnUrl);
    }

    [HttpPost]
    public async Task<IActionResult> Complete(int id, string? returnUrl)
    {
        var a = await _activities.GetByIdAsync(id);
        if (a == null) return NotFound();
        if (a.CreatedByUserId != _currentUser.Id && !_currentUser.CanViewAll) return Forbid();

        a.Complete();
        await _activities.UpdateAsync(a);
        this.Success("Đã đánh dấu hoàn thành.");
        return Back(returnUrl);
    }

    private IActionResult Back(string? returnUrl)
        => !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? Redirect(returnUrl)
            : RedirectToAction(nameof(Index));
}
