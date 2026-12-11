using SaleConnect.Core.Entities;

namespace SaleConnect.Core.Specifications;

public class ProductFilterSpec : Specification<Product>
{
    public ProductFilterSpec(string? search, bool activeOnly, int? page = null, int pageSize = 20)
    {
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            Where(p => p.Code.Contains(s) || p.Name.Contains(s));
        }
        if (activeOnly) Where(p => p.IsActive);
        ApplyOrderBy(p => p.Code);
        if (page.HasValue) ApplyPaging(page.Value, pageSize);
        ReadOnly();
    }
}

public class ProductByCodeSpec : Specification<Product>
{
    public ProductByCodeSpec(string code)
    {
        var c = code.Trim().ToUpperInvariant();
        Where(p => p.Code == c);
        ReadOnly();
    }
}
