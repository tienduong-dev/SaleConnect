using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaleConnect.Core.Constants;
using SaleConnect.Core.Entities;
using SaleConnect.Core.Exceptions;
using SaleConnect.Core.Interfaces;
using SaleConnect.Core.Specifications;
using SaleConnect.Web.Infrastructure;
using SaleConnect.Web.ViewModels;

namespace SaleConnect.Web.Controllers;

/// <summary>Bảng giá sản phẩm / dịch vụ. Mọi người xem được; chỉ Admin và Trưởng phòng được sửa.</summary>
[Authorize]
public class ProductsController : Controller
{
    private readonly IRepository<Product> _products;

    public ProductsController(IRepository<Product> products) => _products = products;

    public async Task<IActionResult> Index(string? search, bool showInactive = false)
        => View(new ProductIndexViewModel
        {
            Search = search,
            ShowInactive = showInactive,
            Items = await _products.ListAsync(new ProductFilterSpec(search, activeOnly: !showInactive))
        });

    [Authorize(Roles = Roles.AdminOrManager)]
    public IActionResult Create() => View("Form", new ProductFormViewModel());

    [HttpPost, Authorize(Roles = Roles.AdminOrManager)]
    public async Task<IActionResult> Create(ProductFormViewModel vm)
    {
        await ValidateUniqueCodeAsync(vm);
        if (!ModelState.IsValid) return View("Form", vm);
        try
        {
            var p = new Product(vm.Code, vm.Name, vm.Unit, vm.UnitPrice, vm.Description);
            await _products.AddAsync(p);
            this.Success($"Đã thêm sản phẩm {p.Code}.");
            return RedirectToAction(nameof(Index));
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View("Form", vm);
        }
    }

    [Authorize(Roles = Roles.AdminOrManager)]
    public async Task<IActionResult> Edit(int id)
    {
        var p = await _products.GetByIdAsync(id);
        if (p == null) return NotFound();
        return View("Form", new ProductFormViewModel
        {
            Id = p.Id, Code = p.Code, Name = p.Name, Unit = p.Unit, UnitPrice = p.UnitPrice, Description = p.Description
        });
    }

    [HttpPost, Authorize(Roles = Roles.AdminOrManager)]
    public async Task<IActionResult> Edit(int id, ProductFormViewModel vm)
    {
        var p = await _products.GetByIdAsync(id);
        if (p == null) return NotFound();
        await ValidateUniqueCodeAsync(vm);
        if (!ModelState.IsValid) return View("Form", vm);
        try
        {
            // Đổi giá chỉ ảnh hưởng báo giá lập sau này; báo giá cũ đã lưu giá riêng.
            p.Update(vm.Code, vm.Name, vm.Unit, vm.UnitPrice, vm.Description);
            await _products.UpdateAsync(p);
            this.Success("Đã cập nhật sản phẩm.");
            return RedirectToAction(nameof(Index));
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View("Form", vm);
        }
    }

    [HttpPost, Authorize(Roles = Roles.AdminOrManager)]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var p = await _products.GetByIdAsync(id);
        if (p == null) return NotFound();
        p.SetActive(!p.IsActive);
        await _products.UpdateAsync(p);
        this.Success(p.IsActive ? $"Đã mở bán lại {p.Code}." : $"Đã ngừng kinh doanh {p.Code}.");
        return RedirectToAction(nameof(Index), new { showInactive = true });
    }

    private async Task ValidateUniqueCodeAsync(ProductFormViewModel vm)
    {
        if (string.IsNullOrWhiteSpace(vm.Code)) return;
        var existing = await _products.FirstOrDefaultAsync(new ProductByCodeSpec(vm.Code));
        if (existing != null && existing.Id != vm.Id)
            ModelState.AddModelError(nameof(vm.Code), "Mã sản phẩm đã tồn tại.");
    }
}
