using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
public class CustomersController : Controller
{
    private const int PageSize = 10;
    private readonly IRepository<Customer> _customers;
    private readonly ICurrentUser _currentUser;
    private readonly IUserLookupService _users;
    private readonly ExcelExportService _excel;

    public CustomersController(IRepository<Customer> customers, ICurrentUser currentUser, IUserLookupService users,
        ExcelExportService excel)
    {
        _excel = excel;
        _customers = customers;
        _currentUser = currentUser;
        _users = users;
    }

    public async Task<IActionResult> Index(string? search, CustomerType? type, int page = 1)
    {
        var owner = _currentUser.OwnerFilter;
        var total = await _customers.CountAsync(new CustomerFilterSpec(search, type, owner));
        var items = await _customers.ListAsync(new CustomerFilterSpec(search, type, owner, page, PageSize));

        return View(new CustomerIndexViewModel
        {
            Search = search, Type = type,
            Result = new PagedResult<Customer>(items, total, page, PageSize),
            UserNames = await _users.GetNameMapAsync()
        });
    }

    public async Task<IActionResult> Export(string? search, CustomerType? type)
    {
        var items = await _customers.ListAsync(new CustomerFilterSpec(search, type, _currentUser.OwnerFilter));
        var bytes = _excel.Customers(items, await _users.GetNameMapAsync());
        return File(bytes, ExcelExportService.ContentType, $"KhachHang_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
    }

    public async Task<IActionResult> Details(int id)
    {
        var customer = await GetAccessibleAsync(id);
        if (customer == null) return NotFound();

        return View(new CustomerDetailsViewModel
        {
            Customer = customer,
            OwnerName = await _users.GetNameAsync(customer.OwnerUserId),
            UserNames = await _users.GetNameMapAsync(),
            Owners = await _users.GetAssigneeOptionsAsync(customer.OwnerUserId)
        });
    }

    public async Task<IActionResult> Create()
    {
        var vm = new CustomerFormViewModel { OwnerUserId = _currentUser.CanViewAll ? null : _currentUser.Id };
        return await FormView(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CustomerFormViewModel vm)
    {
        if (!ModelState.IsValid) return await FormView(vm);

        var owner = _currentUser.CanViewAll ? NullIfEmpty(vm.OwnerUserId) : _currentUser.Id;
        try
        {
            var customer = new Customer(vm.Name, vm.Type, vm.TaxCode, vm.Email, vm.Phone, vm.Address, vm.Industry, owner);
            await _customers.AddAsync(customer);
            this.Success($"Đã thêm khách hàng \"{customer.Name}\".");
            return RedirectToAction(nameof(Details), new { id = customer.Id });
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return await FormView(vm);
        }
    }

    public async Task<IActionResult> Edit(int id)
    {
        var c = await GetAccessibleAsync(id);
        if (c == null) return NotFound();
        return await FormView(new CustomerFormViewModel
        {
            Id = c.Id, Name = c.Name, Type = c.Type, TaxCode = c.TaxCode, Email = c.Email, Phone = c.Phone,
            Address = c.Address, Industry = c.Industry, OwnerUserId = c.OwnerUserId
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, CustomerFormViewModel vm)
    {
        var c = await GetAccessibleAsync(id);
        if (c == null) return NotFound();
        if (!ModelState.IsValid) return await FormView(vm);

        try
        {
            c.UpdateInfo(vm.Name, vm.Type, vm.TaxCode, vm.Email, vm.Phone, vm.Address, vm.Industry);
            if (_currentUser.CanViewAll) c.ChangeOwner(NullIfEmpty(vm.OwnerUserId));
            await _customers.UpdateAsync(c);
            this.Success("Đã cập nhật thông tin khách hàng.");
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return await FormView(vm);
        }
    }

    [HttpPost]
    public async Task<IActionResult> AddContact(ContactFormViewModel vm)
    {
        var c = await GetAccessibleAsync(vm.CustomerId);
        if (c == null) return NotFound();
        if (!ModelState.IsValid)
        {
            this.Error(string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
            return RedirectToAction(nameof(Details), new { id = vm.CustomerId });
        }

        c.AddContact(vm.FullName, vm.Position, vm.Email, vm.Phone, vm.IsPrimary);
        await _customers.UpdateAsync(c);
        this.Success($"Đã thêm người liên hệ \"{vm.FullName}\".");
        return RedirectToAction(nameof(Details), new { id = vm.CustomerId });
    }

    [HttpPost]
    public async Task<IActionResult> RemoveContact(int id, int contactId)
    {
        var c = await GetAccessibleAsync(id);
        if (c == null) return NotFound();
        c.RemoveContact(contactId);
        await _customers.UpdateAsync(c);
        this.Success("Đã xoá người liên hệ.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, Authorize(Roles = Roles.AdminOrManager)]
    public async Task<IActionResult> Delete(int id)
    {
        var c = await _customers.FirstOrDefaultAsync(new CustomerWithDetailsSpec(id));
        if (c == null) return NotFound();
        if (c.Deals.Count > 0)
        {
            this.Error("Khách hàng đã có cơ hội bán hàng, không thể xoá.");
            return RedirectToAction(nameof(Details), new { id });
        }
        try
        {
            await _customers.DeleteAsync(c);
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            this.Error("Không thể xoá khách hàng vì còn dữ liệu liên quan (ví dụ: được chuyển đổi từ lead).");
            return RedirectToAction(nameof(Details), new { id });
        }
        this.Success($"Đã xoá khách hàng \"{c.Name}\".");
        return RedirectToAction(nameof(Index));
    }

    private async Task<Customer?> GetAccessibleAsync(int id)
    {
        var c = await _customers.FirstOrDefaultAsync(new CustomerWithDetailsSpec(id));
        return c != null && _currentUser.CanAccess(c.OwnerUserId) ? c : null;
    }

    private async Task<IActionResult> FormView(CustomerFormViewModel vm)
    {
        vm.Owners = await _users.GetAssigneeOptionsAsync(vm.OwnerUserId);
        return View("Form", vm);
    }

    private static string? NullIfEmpty(string? s) => string.IsNullOrWhiteSpace(s) ? null : s;
}
