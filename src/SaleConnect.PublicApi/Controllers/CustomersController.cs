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
[Route("api/customers")]
[Authorize]
[Produces("application/json")]
public class CustomersController : ControllerBase
{
    private readonly IRepository<Customer> _customers;
    private readonly IApiCurrentUser _currentUser;

    public CustomersController(IRepository<Customer> customers, IApiCurrentUser currentUser)
    {
        _customers = customers;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResponse<CustomerDto>>> List(
        [FromQuery] string? search, [FromQuery] CustomerType? type, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        var total = await _customers.CountAsync(new CustomerFilterSpec(search, type, _currentUser.OwnerFilter));
        var items = await _customers.ListAsync(new CustomerFilterSpec(search, type, _currentUser.OwnerFilter, page, pageSize));
        return new PagedResponse<CustomerDto>(items.Select(CustomerDto.From).ToList(), page, pageSize, total);
    }

    /// <summary>Chi tiết khách hàng kèm người liên hệ và cơ hội.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerDetailDto>> Get(int id)
    {
        var c = await _customers.FirstOrDefaultAsync(new CustomerWithDetailsSpec(id));
        if (c == null || !_currentUser.CanAccess(c.OwnerUserId)) return NotFound();
        return new CustomerDetailDto(
            CustomerDto.From(c),
            c.Contacts.Select(ContactDto.From).ToList(),
            c.Deals.OrderBy(d => d.IsClosed).ThenByDescending(d => d.Value).Select(DealDto.From).ToList());
    }
}
