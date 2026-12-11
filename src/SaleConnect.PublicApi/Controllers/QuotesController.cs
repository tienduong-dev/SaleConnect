using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;
using SaleConnect.Core.Interfaces;
using SaleConnect.Core.Specifications;
using SaleConnect.PublicApi.Auth;
using SaleConnect.PublicApi.Dtos;

namespace SaleConnect.PublicApi.Controllers;

/// <summary>Xem báo giá và cập nhật phản hồi của khách. Soạn báo giá thực hiện trên bản web.</summary>
[ApiController]
[Route("api/quotes")]
[Authorize]
[Produces("application/json")]
public class QuotesController : ControllerBase
{
    private readonly IRepository<Quote> _quotes;
    private readonly IApiCurrentUser _currentUser;

    public QuotesController(IRepository<Quote> quotes, IApiCurrentUser currentUser)
    {
        _quotes = quotes;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResponse<QuoteDto>>> List(
        [FromQuery] string? search, [FromQuery] QuoteStatus? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        var total = await _quotes.CountAsync(new QuoteFilterSpec(search, status, _currentUser.OwnerFilter));
        var items = await _quotes.ListAsync(new QuoteFilterSpec(search, status, _currentUser.OwnerFilter, page, pageSize));
        return new PagedResponse<QuoteDto>(items.Select(QuoteDto.From).ToList(), page, pageSize, total);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<QuoteDto>> Get(int id)
    {
        var q = await GetAccessibleAsync(id);
        return q == null ? NotFound() : QuoteDto.From(q);
    }

    /// <summary>Đánh dấu đã gửi khách (báo giá phải có ít nhất 1 dòng).</summary>
    [HttpPost("{id:int}/send")]
    public Task<ActionResult<QuoteDto>> Send(int id) => Apply(id, q => q.MarkSent());

    /// <summary>Khách đồng ý: cơ hội chuyển sang Thành công với giá trị bằng tổng báo giá.</summary>
    [HttpPost("{id:int}/accept")]
    public Task<ActionResult<QuoteDto>> Accept(int id) => Apply(id, q => q.Accept());

    [HttpPost("{id:int}/reject")]
    public Task<ActionResult<QuoteDto>> Reject(int id) => Apply(id, q => q.Reject());

    private async Task<ActionResult<QuoteDto>> Apply(int id, Action<Quote> action)
    {
        var q = await GetAccessibleAsync(id);
        if (q == null) return NotFound();
        action(q);
        await _quotes.UpdateAsync(q);
        return QuoteDto.From(q);
    }

    private async Task<Quote?> GetAccessibleAsync(int id)
    {
        var q = await _quotes.FirstOrDefaultAsync(new QuoteWithDetailsSpec(id));
        return q != null && _currentUser.CanAccess(q.Deal?.OwnerUserId) ? q : null;
    }
}
