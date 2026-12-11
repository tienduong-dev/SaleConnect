using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;

namespace SaleConnect.Core.Specifications;

public class CustomerFilterSpec : Specification<Customer>
{
    public CustomerFilterSpec(string? search, CustomerType? type, string? ownerUserId, int? page = null, int pageSize = 10)
    {
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            Where(c => c.Name.Contains(s)
                       || (c.Email != null && c.Email.Contains(s))
                       || (c.Phone != null && c.Phone.Contains(s))
                       || (c.TaxCode != null && c.TaxCode.Contains(s)));
        }
        if (type.HasValue) Where(c => c.Type == type.Value);
        if (ownerUserId != null) Where(c => c.OwnerUserId == ownerUserId);

        Include(nameof(Customer.Contacts));
        ApplyOrderBy(c => c.Name);
        if (page.HasValue) ApplyPaging(page.Value, pageSize);
        ReadOnly();
    }
}

/// <summary>Khách hàng kèm người liên hệ, cơ hội và hoạt động – dùng cho trang chi tiết.</summary>
public class CustomerWithDetailsSpec : Specification<Customer>
{
    public CustomerWithDetailsSpec(int id)
    {
        Where(c => c.Id == id);
        Include(nameof(Customer.Contacts));
        Include(nameof(Customer.Deals));
        Include(nameof(Customer.Activities));
    }
}

public class CustomersOfOwnerSpec : Specification<Customer>
{
    public CustomersOfOwnerSpec(string? ownerUserId)
    {
        if (ownerUserId != null) Where(c => c.OwnerUserId == ownerUserId);
        ApplyOrderBy(c => c.Name);
        ReadOnly();
    }
}
