using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaleConnect.Core.Constants;
using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;
using SaleConnect.Core.Interfaces;
using SaleConnect.Core.Services;
using SaleConnect.Core.Specifications;
using SaleConnect.PublicApi.Auth;
using SaleConnect.PublicApi.Dtos;

namespace SaleConnect.PublicApi.Controllers;

[ApiController]
[Route("api/leads")]
[Authorize]
[Produces("application/json")]
public class LeadsController : ControllerBase
{
    private readonly IRepository<Lead> _leads;
    private readonly ILeadConversionService _conversion;
    private readonly IApiCurrentUser _currentUser;

    public LeadsController(IRepository<Lead> leads, ILeadConversionService conversion, IApiCurrentUser currentUser)
    {
        _leads = leads;
        _conversion = conversion;
        _currentUser = currentUser;
    }

    /// <summary>Danh sách lead (mặc định ẩn lead đã chuyển đổi). Nhân viên chỉ thấy lead được giao.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResponse<LeadDto>>> List(
        [FromQuery] string? search, [FromQuery] LeadStatus? status, [FromQuery] LeadSource? source,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        var filter = new LeadFilter(search, status, source, null);
        var total = await _leads.CountAsync(new LeadFilterSpec(filter, _currentUser.OwnerFilter));
        var items = await _leads.ListAsync(new LeadFilterSpec(filter, _currentUser.OwnerFilter, page, pageSize));
        return new PagedResponse<LeadDto>(items.Select(LeadDto.From).ToList(), page, pageSize, total);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LeadDto>> Get(int id)
    {
        var lead = await GetAccessibleAsync(id);
        return lead == null ? NotFound() : LeadDto.From(lead);
    }

    /// <summary>Tạo lead. Nhân viên tạo thì lead tự thuộc về họ.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(LeadDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<LeadDto>> Create(SaveLeadRequest req)
    {
        var assignee = _currentUser.CanViewAll ? NullIfEmpty(req.AssignedToUserId) : _currentUser.Id;
        var lead = new Lead(req.FullName, req.CompanyName, req.Email, req.Phone, req.Source, req.Notes, assignee);
        await _leads.AddAsync(lead);
        return CreatedAtAction(nameof(Get), new { id = lead.Id }, LeadDto.From(lead));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<LeadDto>> Update(int id, SaveLeadRequest req)
    {
        var lead = await GetAccessibleAsync(id);
        if (lead == null) return NotFound();
        lead.UpdateInfo(req.FullName, req.CompanyName, req.Email, req.Phone, req.Source, req.Notes);
        if (_currentUser.CanViewAll) lead.AssignTo(NullIfEmpty(req.AssignedToUserId));
        await _leads.UpdateAsync(lead);
        return LeadDto.From(lead);
    }

    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<LeadDto>> ChangeStatus(int id, ChangeLeadStatusRequest req)
    {
        var lead = await GetAccessibleAsync(id);
        if (lead == null) return NotFound();
        lead.ChangeStatus(req.Status);
        await _leads.UpdateAsync(lead);
        return LeadDto.From(lead);
    }

    /// <summary>Chuyển lead thành khách hàng (kèm cơ hội nếu CreateDeal = true).</summary>
    [HttpPost("{id:int}/convert")]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<CustomerDto>> Convert(int id, ConvertLeadApiRequest req)
    {
        var lead = await GetAccessibleAsync(id);
        if (lead == null) return NotFound();
        var customer = await _conversion.ConvertAsync(id,
            new ConvertLeadRequest(req.CreateDeal, req.DealTitle, req.DealValue, req.ExpectedCloseDate), _currentUser.Id);
        return CreatedAtAction(nameof(CustomersController.Get), "Customers", new { id = customer.Id }, CustomerDto.From(customer));
    }

    [HttpDelete("{id:int}"), Authorize(Roles = Roles.AdminOrManager)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id)
    {
        var lead = await _leads.GetByIdAsync(id);
        if (lead == null) return NotFound();
        if (lead.IsConverted)
            return Problem(statusCode: 400, title: "Yêu cầu không hợp lệ", detail: "Không xoá lead đã chuyển đổi.");
        await _leads.DeleteAsync(lead);
        return NoContent();
    }

    private async Task<Lead?> GetAccessibleAsync(int id)
    {
        var lead = await _leads.GetByIdAsync(id);
        return lead != null && _currentUser.CanAccess(lead.AssignedToUserId) ? lead : null;
    }

    private static string? NullIfEmpty(string? s) => string.IsNullOrWhiteSpace(s) ? null : s;
}
