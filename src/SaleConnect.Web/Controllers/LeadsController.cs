using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaleConnect.Core.Constants;
using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;
using SaleConnect.Core.Exceptions;
using SaleConnect.Core.Interfaces;
using SaleConnect.Core.Services;
using SaleConnect.Core.Specifications;
using SaleConnect.Web.Infrastructure;
using SaleConnect.Web.Services;
using SaleConnect.Web.ViewModels;

namespace SaleConnect.Web.Controllers;

[Authorize]
public class LeadsController : Controller
{
    private const int PageSize = 10;
    private readonly IRepository<Lead> _leads;
    private readonly IRepository<Activity> _activities;
    private readonly ILeadConversionService _conversion;
    private readonly ICurrentUser _currentUser;
    private readonly IUserLookupService _users;
    private readonly ExcelExportService _excel;

    public LeadsController(IRepository<Lead> leads, IRepository<Activity> activities,
        ILeadConversionService conversion, ICurrentUser currentUser, IUserLookupService users, ExcelExportService excel)
    {
        _excel = excel;
        _leads = leads;
        _activities = activities;
        _conversion = conversion;
        _currentUser = currentUser;
        _users = users;
    }

    // GET /Leads?search=&status=&source=&assignedTo=&page=
    public async Task<IActionResult> Index(string? search, LeadStatus? status, LeadSource? source, string? assignedTo, int page = 1)
    {
        var filter = new LeadFilter(search, status, source, _currentUser.CanViewAll ? assignedTo : null);
        var owner = _currentUser.OwnerFilter;

        var total = await _leads.CountAsync(new LeadFilterSpec(filter, owner));
        var items = await _leads.ListAsync(new LeadFilterSpec(filter, owner, page, PageSize));

        return View(new LeadIndexViewModel
        {
            Search = search, Status = status, Source = source, AssignedTo = assignedTo,
            Result = new PagedResult<Lead>(items, total, page, PageSize),
            UserNames = await _users.GetNameMapAsync(),
            Assignees = await _users.GetAssigneeOptionsAsync(assignedTo)
        });
    }

    /// <summary>Xuất Excel theo đúng bộ lọc đang xem (không phân trang).</summary>
    public async Task<IActionResult> Export(string? search, LeadStatus? status, LeadSource? source, string? assignedTo)
    {
        var filter = new LeadFilter(search, status, source, _currentUser.CanViewAll ? assignedTo : null);
        var items = await _leads.ListAsync(new LeadFilterSpec(filter, _currentUser.OwnerFilter));
        var bytes = _excel.Leads(items, await _users.GetNameMapAsync());
        return File(bytes, ExcelExportService.ContentType, $"Lead_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
    }

    public async Task<IActionResult> Details(int id)
    {
        var lead = await GetAccessibleLeadAsync(id);
        if (lead == null) return NotFound();

        return View(new LeadDetailsViewModel
        {
            Lead = lead,
            AssignedToName = await _users.GetNameAsync(lead.AssignedToUserId),
            Activities = await _activities.ListAsync(new ActivitiesOfLeadSpec(id)),
            Assignees = await _users.GetAssigneeOptionsAsync(lead.AssignedToUserId),
            UserNames = await _users.GetNameMapAsync()
        });
    }

    public async Task<IActionResult> Create()
    {
        var vm = new LeadFormViewModel { AssignedToUserId = _currentUser.CanViewAll ? null : _currentUser.Id };
        vm.Assignees = await _users.GetAssigneeOptionsAsync(vm.AssignedToUserId);
        return View("Form", vm);
    }

    [HttpPost]
    public async Task<IActionResult> Create(LeadFormViewModel vm)
    {
        ValidateContactInfo(vm);
        if (!ModelState.IsValid) return await FormView(vm);

        // Nhân viên tạo lead thì lead thuộc về chính họ
        var assignee = _currentUser.CanViewAll ? NullIfEmpty(vm.AssignedToUserId) : _currentUser.Id;
        try
        {
            var lead = new Lead(vm.FullName, vm.CompanyName, vm.Email, vm.Phone, vm.Source, vm.Notes, assignee);
            await _leads.AddAsync(lead);
            this.Success($"Đã thêm lead \"{lead.FullName}\".");
            return RedirectToAction(nameof(Details), new { id = lead.Id });
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return await FormView(vm);
        }
    }

    public async Task<IActionResult> Edit(int id)
    {
        var lead = await GetAccessibleLeadAsync(id);
        if (lead == null) return NotFound();
        if (lead.IsConverted)
        {
            this.Error("Lead đã chuyển thành khách hàng, không thể sửa.");
            return RedirectToAction(nameof(Details), new { id });
        }

        var vm = new LeadFormViewModel
        {
            Id = lead.Id, FullName = lead.FullName, CompanyName = lead.CompanyName, Email = lead.Email,
            Phone = lead.Phone, Source = lead.Source, Notes = lead.Notes, AssignedToUserId = lead.AssignedToUserId
        };
        return await FormView(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, LeadFormViewModel vm)
    {
        var lead = await GetAccessibleLeadAsync(id);
        if (lead == null) return NotFound();

        ValidateContactInfo(vm);
        if (!ModelState.IsValid) return await FormView(vm);

        try
        {
            lead.UpdateInfo(vm.FullName, vm.CompanyName, vm.Email, vm.Phone, vm.Source, vm.Notes);
            if (_currentUser.CanViewAll) lead.AssignTo(NullIfEmpty(vm.AssignedToUserId));
            await _leads.UpdateAsync(lead);
            this.Success("Đã cập nhật lead.");
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return await FormView(vm);
        }
    }

    [HttpPost]
    public async Task<IActionResult> ChangeStatus(int id, LeadStatus status)
    {
        var lead = await GetAccessibleLeadAsync(id);
        if (lead == null) return NotFound();
        lead.ChangeStatus(status); // DomainException được DomainExceptionFilter xử lý
        await _leads.UpdateAsync(lead);
        this.Success($"Đã chuyển trạng thái sang \"{status.GetDisplayName()}\".");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, Authorize(Roles = Roles.AdminOrManager)]
    public async Task<IActionResult> Assign(int id, string? userId)
    {
        var lead = await _leads.GetByIdAsync(id);
        if (lead == null) return NotFound();
        lead.AssignTo(NullIfEmpty(userId));
        await _leads.UpdateAsync(lead);
        this.Success($"Đã phân công cho {await _users.GetNameAsync(lead.AssignedToUserId)}.");
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Convert(int id)
    {
        var lead = await GetAccessibleLeadAsync(id);
        if (lead == null) return NotFound();
        if (lead.IsConverted) return RedirectToAction("Details", "Customers", new { id = lead.ConvertedCustomerId });

        return View(new ConvertLeadViewModel
        {
            LeadId = lead.Id, LeadName = lead.FullName, CompanyName = lead.CompanyName,
            DealTitle = $"Cơ hội từ {lead.CompanyName ?? lead.FullName}",
            ExpectedCloseDate = DateTime.Today.AddDays(30)
        });
    }

    [HttpPost]
    public async Task<IActionResult> Convert(int id, ConvertLeadViewModel vm)
    {
        var lead = await GetAccessibleLeadAsync(id);
        if (lead == null) return NotFound();
        if (!ModelState.IsValid) return View(vm);

        try
        {
            var customer = await _conversion.ConvertAsync(id,
                new ConvertLeadRequest(vm.CreateDeal, vm.DealTitle, vm.DealValue, vm.ExpectedCloseDate),
                _currentUser.Id);
            this.Success($"Đã chuyển \"{lead.FullName}\" thành khách hàng.");
            return RedirectToAction("Details", "Customers", new { id = customer.Id });
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View(vm);
        }
    }

    [HttpPost, Authorize(Roles = Roles.AdminOrManager)]
    public async Task<IActionResult> Delete(int id)
    {
        var lead = await _leads.GetByIdAsync(id);
        if (lead == null) return NotFound();
        if (lead.IsConverted)
        {
            this.Error("Không xoá lead đã chuyển đổi để giữ lịch sử bán hàng.");
            return RedirectToAction(nameof(Details), new { id });
        }
        await _leads.DeleteAsync(lead);
        this.Success($"Đã xoá lead \"{lead.FullName}\".");
        return RedirectToAction(nameof(Index));
    }

    // ===== Hàm phụ =====

    /// <summary>Lấy lead nếu người dùng có quyền xem (nhân viên chỉ xem lead được giao cho mình).</summary>
    private async Task<Lead?> GetAccessibleLeadAsync(int id)
    {
        var lead = await _leads.GetByIdAsync(id);
        return lead != null && _currentUser.CanAccess(lead.AssignedToUserId) ? lead : null;
    }

    private void ValidateContactInfo(LeadFormViewModel vm)
    {
        if (string.IsNullOrWhiteSpace(vm.Email) && string.IsNullOrWhiteSpace(vm.Phone))
            ModelState.AddModelError(nameof(vm.Phone), "Cần có ít nhất email hoặc số điện thoại.");
    }

    private async Task<IActionResult> FormView(LeadFormViewModel vm)
    {
        vm.Assignees = await _users.GetAssigneeOptionsAsync(vm.AssignedToUserId);
        return View("Form", vm);
    }

    private static string? NullIfEmpty(string? s) => string.IsNullOrWhiteSpace(s) ? null : s;
}
