using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;
using SaleConnect.Core.Interfaces;
using SaleConnect.Core.Specifications;
using SaleConnect.PublicApi.Auth;
using SaleConnect.PublicApi.Dtos;

namespace SaleConnect.PublicApi.Controllers;

[ApiController]
[Route("api/deals")]
[Authorize]
[Produces("application/json")]
public class DealsController : ControllerBase
{
    private readonly IRepository<Deal> _deals;
    private readonly IRepository<Customer> _customers;
    private readonly IApiCurrentUser _currentUser;

    public DealsController(IRepository<Deal> deals, IRepository<Customer> customers, IApiCurrentUser currentUser)
    {
        _deals = deals;
        _customers = customers;
        _currentUser = currentUser;
    }

    /// <summary>Dữ liệu bảng Kanban: 6 cột giai đoạn, cơ hội đã đóng chỉ lấy 30 ngày gần nhất.</summary>
    [HttpGet("board")]
    public async Task<ActionResult<IReadOnlyList<DealColumnDto>>> Board([FromQuery] string? search)
    {
        var deals = await _deals.ListAsync(new DealsBoardSpec(_currentUser.OwnerFilter, DateTime.Now.AddDays(-30), search));
        return Enum.GetValues<DealStage>().Select(stage =>
        {
            var inStage = deals.Where(d => d.Stage == stage).ToList();
            return new DealColumnDto(stage, stage.GetDisplayName(), inStage.Count, inStage.Sum(d => d.Value),
                inStage.Select(DealDto.From).ToList());
        }).ToList();
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DealDto>> Get(int id)
    {
        var d = await GetAccessibleAsync(id);
        return d == null ? NotFound() : DealDto.From(d);
    }

    /// <summary>Tạo cơ hội cho một khách hàng (thông qua Customer – aggregate root).</summary>
    [HttpPost]
    [ProducesResponseType(typeof(DealDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<DealDto>> Create(CreateDealRequest req)
    {
        var customer = await _customers.GetByIdAsync(req.CustomerId);
        if (customer == null || !_currentUser.CanAccess(customer.OwnerUserId))
            return Problem(statusCode: 400, title: "Yêu cầu không hợp lệ", detail: "Khách hàng không tồn tại hoặc bạn không phụ trách.");

        // Nhân viên tạo thì cơ hội thuộc về họ; Trưởng phòng không chọn thì lấy người phụ trách khách hàng
        var owner = _currentUser.CanViewAll
            ? (string.IsNullOrWhiteSpace(req.OwnerUserId) ? null : req.OwnerUserId)
            : _currentUser.Id;
        var deal = customer.AddDeal(req.Title, req.Value, req.ExpectedCloseDate, owner);
        await _customers.UpdateAsync(customer);
        return CreatedAtAction(nameof(Get), new { id = deal.Id }, DealDto.From(deal));
    }

    /// <summary>Chuyển giai đoạn. Ví dụ: { "stage": "Lost", "lostReason": "Giá cao" }.</summary>
    [HttpPost("{id:int}/stage")]
    public async Task<ActionResult<DealDto>> ChangeStage(int id, ChangeStageRequest req)
    {
        var d = await GetAccessibleAsync(id);
        if (d == null) return NotFound();

        if (req.Stage == DealStage.Lost) d.MarkLost(req.LostReason ?? "");
        else d.MoveTo(req.Stage); // quy tắc (cơ hội đã đóng, thiếu lý do...) nằm trong entity → lỗi thành 400
        await _deals.UpdateAsync(d);
        return DealDto.From(d);
    }

    [HttpPost("{id:int}/reopen")]
    public async Task<ActionResult<DealDto>> Reopen(int id)
    {
        var d = await GetAccessibleAsync(id);
        if (d == null) return NotFound();
        d.Reopen();
        await _deals.UpdateAsync(d);
        return DealDto.From(d);
    }

    private async Task<Deal?> GetAccessibleAsync(int id)
    {
        var d = await _deals.FirstOrDefaultAsync(new DealWithCustomerSpec(id));
        return d != null && _currentUser.CanAccess(d.OwnerUserId) ? d : null;
    }
}
