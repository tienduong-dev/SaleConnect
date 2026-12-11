using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;

namespace SaleConnect.Core.Specifications;

/// <summary>Danh sách báo giá; ownerUserId != null = chỉ báo giá thuộc cơ hội của nhân viên đó.</summary>
public class QuoteFilterSpec : Specification<Quote>
{
    public QuoteFilterSpec(string? search, QuoteStatus? status, string? ownerUserId, int? page = null, int pageSize = 10)
    {
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            Where(q => q.QuoteNumber.Contains(s) || q.Customer!.Name.Contains(s) || q.Deal!.Title.Contains(s));
        }
        if (status.HasValue) Where(q => q.Status == status.Value);
        if (ownerUserId != null) Where(q => q.Deal!.OwnerUserId == ownerUserId);

        Include(nameof(Quote.Customer));
        Include(nameof(Quote.Deal));
        Include(nameof(Quote.Items));
        ApplyOrderByDescending(q => q.CreatedAt);
        if (page.HasValue) ApplyPaging(page.Value, pageSize);
        ReadOnly();
    }
}

/// <summary>Báo giá đầy đủ: dòng hàng, khách hàng (kèm người liên hệ), cơ hội.</summary>
public class QuoteWithDetailsSpec : Specification<Quote>
{
    public QuoteWithDetailsSpec(int id)
    {
        Where(q => q.Id == id);
        Include(nameof(Quote.Items));
        Include("Customer.Contacts");
        Include(nameof(Quote.Deal));
    }
}

public class QuotesOfDealSpec : Specification<Quote>
{
    public QuotesOfDealSpec(int dealId)
    {
        Where(q => q.DealId == dealId);
        Include(nameof(Quote.Items));
        ApplyOrderByDescending(q => q.CreatedAt);
        ReadOnly();
    }
}

/// <summary>Báo giá có số bắt đầu bằng tiền tố của năm – dùng để sinh số báo giá tiếp theo.</summary>
public class QuotesWithPrefixSpec : Specification<Quote>
{
    public QuotesWithPrefixSpec(string prefix)
    {
        Where(q => q.QuoteNumber.StartsWith(prefix));
        ApplyOrderByDescending(q => q.QuoteNumber);
        ApplyTake(1);
        ReadOnly();
    }
}
