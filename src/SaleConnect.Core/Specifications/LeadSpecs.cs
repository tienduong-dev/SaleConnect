using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;

namespace SaleConnect.Core.Specifications;

public record LeadFilter(string? Search, LeadStatus? Status, LeadSource? Source, string? AssignedToUserId);

/// <summary>Lọc lead theo từ khoá/trạng thái/nguồn; ownerUserId != null nghĩa là nhân viên chỉ thấy lead của mình.</summary>
public class LeadFilterSpec : Specification<Lead>
{
    public LeadFilterSpec(LeadFilter filter, string? ownerUserId, int? page = null, int pageSize = 10)
    {
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim();
            Where(l => l.FullName.Contains(s)
                       || (l.CompanyName != null && l.CompanyName.Contains(s))
                       || (l.Email != null && l.Email.Contains(s))
                       || (l.Phone != null && l.Phone.Contains(s)));
        }
        if (filter.Status.HasValue) Where(l => l.Status == filter.Status.Value);
        else Where(l => l.Status != LeadStatus.Converted); // mặc định ẩn lead đã chuyển đổi

        if (filter.Source.HasValue) Where(l => l.Source == filter.Source.Value);
        if (!string.IsNullOrEmpty(filter.AssignedToUserId)) Where(l => l.AssignedToUserId == filter.AssignedToUserId);
        if (ownerUserId != null) Where(l => l.AssignedToUserId == ownerUserId);

        ApplyOrderByDescending(l => l.CreatedAt);
        if (page.HasValue) ApplyPaging(page.Value, pageSize);
        ReadOnly();
    }
}

public class LeadsCreatedSinceSpec : Specification<Lead>
{
    public LeadsCreatedSinceSpec(DateTime from, string? ownerUserId)
    {
        Where(l => l.CreatedAt >= from);
        if (ownerUserId != null) Where(l => l.AssignedToUserId == ownerUserId);
        ReadOnly();
    }
}
