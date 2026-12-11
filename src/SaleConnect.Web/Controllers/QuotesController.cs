using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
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

/// <summary>
/// Báo giá: lập từ một cơ hội, thêm dòng hàng khi còn Nháp, gửi khách, ghi nhận phản hồi, in / lưu PDF.
/// Quyền xem/sửa theo nhân viên phụ trách cơ hội.
/// </summary>
[Authorize]
public class QuotesController : Controller
{
    private const int PageSize = 10;
    private readonly IRepository<Quote> _quotes;
    private readonly IRepository<Deal> _deals;
    private readonly IRepository<Product> _products;
    private readonly IQuoteService _quoteService;
    private readonly ICurrentUser _currentUser;
    private readonly IUserLookupService _users;
    private readonly CompanyInfo _company;

    public QuotesController(IRepository<Quote> quotes, IRepository<Deal> deals, IRepository<Product> products,
        IQuoteService quoteService, ICurrentUser currentUser, IUserLookupService users, IOptions<CompanyInfo> company)
    {
        _quotes = quotes;
        _deals = deals;
        _products = products;
        _quoteService = quoteService;
        _currentUser = currentUser;
        _users = users;
        _company = company.Value;
    }

    public async Task<IActionResult> Index(string? search, QuoteStatus? status, int page = 1)
    {
        var owner = _currentUser.OwnerFilter;
        var total = await _quotes.CountAsync(new QuoteFilterSpec(search, status, owner));
        var items = await _quotes.ListAsync(new QuoteFilterSpec(search, status, owner, page, PageSize));
        return View(new QuoteIndexViewModel
        {
            Search = search, Status = status,
            Result = new PagedResult<Quote>(items, total, page, PageSize)
        });
    }

    /// <summary>Tạo báo giá nháp từ trang chi tiết cơ hội rồi chuyển sang trang soạn.</summary>
    [HttpPost]
    public async Task<IActionResult> Create(int dealId)
    {
        var deal = await _deals.FirstOrDefaultAsync(new DealWithCustomerSpec(dealId));
        if (deal == null || !_currentUser.CanAccess(deal.OwnerUserId)) return NotFound();

        var quote = await _quoteService.CreateDraftAsync(deal, _currentUser.Id);
        this.Success($"Đã tạo báo giá {quote.QuoteNumber}. Hãy thêm các dòng hàng.");
        return RedirectToAction(nameof(Edit), new { id = quote.Id });
    }

    public async Task<IActionResult> Details(int id)
    {
        var q = await GetAccessibleAsync(id);
        if (q == null) return NotFound();
        return View(await BuildDetailsAsync(q));
    }

    /// <summary>Trang in riêng (không có menu) – bấm In rồi chọn "Lưu dưới dạng PDF".</summary>
    public async Task<IActionResult> Print(int id)
    {
        var q = await GetAccessibleAsync(id);
        if (q == null) return NotFound();
        return View(await BuildDetailsAsync(q));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var q = await GetAccessibleAsync(id);
        if (q == null) return NotFound();
        if (!q.IsEditable)
        {
            this.Error("Báo giá đã gửi khách, không sửa được nữa.");
            return RedirectToAction(nameof(Details), new { id });
        }
        return View(await BuildEditAsync(q));
    }

    [HttpPost]
    public async Task<IActionResult> UpdateTerms(QuoteTermsViewModel vm)
    {
        var q = await GetAccessibleAsync(vm.Id);
        if (q == null) return NotFound();
        if (!ModelState.IsValid)
        {
            this.Error(string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
            return RedirectToAction(nameof(Edit), new { id = vm.Id });
        }
        q.UpdateTerms(vm.IssueDate, vm.ValidUntil, vm.DiscountPercent, vm.VatPercent, vm.Notes);
        await _quotes.UpdateAsync(q);
        this.Success("Đã lưu điều khoản báo giá.");
        return RedirectToAction(nameof(Edit), new { id = vm.Id });
    }

    [HttpPost]
    public async Task<IActionResult> AddItem(QuoteItemFormViewModel vm)
    {
        var q = await GetAccessibleAsync(vm.QuoteId);
        if (q == null) return NotFound();
        if (!ModelState.IsValid)
        {
            this.Error(string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
            return RedirectToAction(nameof(Edit), new { id = vm.QuoteId });
        }

        if (vm.ProductId is int productId)
        {
            var product = await _products.GetByIdAsync(productId) ?? throw new DomainException("Không tìm thấy sản phẩm.");
            q.AddProduct(product, vm.Quantity);
        }
        else
        {
            // Dòng tự nhập: hàng hoá / dịch vụ không có trong bảng giá
            q.AddItem(null, vm.CustomName ?? "", vm.Unit ?? "", vm.UnitPrice ?? 0, vm.Quantity);
        }
        await _quotes.UpdateAsync(q);
        return RedirectToAction(nameof(Edit), new { id = vm.QuoteId });
    }

    [HttpPost]
    public async Task<IActionResult> RemoveItem(int id, int itemId)
    {
        var q = await GetAccessibleAsync(id);
        if (q == null) return NotFound();
        q.RemoveItem(itemId);
        await _quotes.UpdateAsync(q);
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Send(int id)
    {
        var q = await GetAccessibleAsync(id);
        if (q == null) return NotFound();
        q.MarkSent(); // tự chuyển cơ hội sang "Gửi báo giá" nếu đang ở giai đoạn sớm hơn
        await _quotes.UpdateAsync(q);
        this.Success($"Đã đánh dấu gửi báo giá {q.QuoteNumber} cho khách.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Accept(int id)
    {
        var q = await GetAccessibleAsync(id);
        if (q == null) return NotFound();
        q.Accept(); // cập nhật giá trị cơ hội = tổng báo giá và chuyển cơ hội sang Thành công
        await _quotes.UpdateAsync(q); // lưu báo giá + cơ hội trong cùng một lần SaveChanges
        this.Success($"Khách đã đồng ý báo giá {q.QuoteNumber}. Cơ hội chuyển sang Thành công.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Reject(int id)
    {
        var q = await GetAccessibleAsync(id);
        if (q == null) return NotFound();
        q.Reject();
        await _quotes.UpdateAsync(q);
        this.Success($"Đã ghi nhận khách từ chối báo giá {q.QuoteNumber}.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var q = await GetAccessibleAsync(id);
        if (q == null) return NotFound();
        if (!q.IsEditable)
        {
            this.Error("Chỉ xoá được báo giá Nháp; báo giá đã gửi được giữ lại làm chứng từ.");
            return RedirectToAction(nameof(Details), new { id });
        }
        var dealId = q.DealId;
        await _quotes.DeleteAsync(q);
        this.Success($"Đã xoá báo giá nháp {q.QuoteNumber}.");
        return RedirectToAction("Details", "Deals", new { id = dealId });
    }

    // ===== Hàm phụ =====

    private async Task<Quote?> GetAccessibleAsync(int id)
    {
        var q = await _quotes.FirstOrDefaultAsync(new QuoteWithDetailsSpec(id));
        return q != null && _currentUser.CanAccess(q.Deal?.OwnerUserId) ? q : null;
    }

    private async Task<QuoteDetailsViewModel> BuildDetailsAsync(Quote q) => new()
    {
        Quote = q,
        Company = _company,
        OwnerName = await _users.GetNameAsync(q.CreatedByUserId),
        PrimaryContact = q.Customer?.Contacts.FirstOrDefault(c => c.IsPrimary),
        CanDelete = q.IsEditable
    };

    private async Task<QuoteEditViewModel> BuildEditAsync(Quote q) => new()
    {
        Quote = q,
        Terms = new QuoteTermsViewModel
        {
            Id = q.Id, IssueDate = q.IssueDate, ValidUntil = q.ValidUntil,
            DiscountPercent = q.DiscountPercent, VatPercent = q.VatPercent, Notes = q.Notes
        },
        NewItem = new QuoteItemFormViewModel { QuoteId = q.Id },
        Products = await _products.ListAsync(new ProductFilterSpec(null, activeOnly: true))
    };
}
