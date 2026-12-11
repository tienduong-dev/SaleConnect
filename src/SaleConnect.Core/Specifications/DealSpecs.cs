using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;

namespace SaleConnect.Core.Specifications;

/// <summary>
/// Cơ hội cho bảng Kanban: tất cả cơ hội đang mở + cơ hội đã đóng trong khoảng thời gian gần đây.
/// </summary>
public class DealsBoardSpec : Specification<Deal>
{
    public DealsBoardSpec(string? ownerUserId, DateTime closedSince, string? search = null)
    {
        Where(d => (d.Stage != DealStage.Won && d.Stage != DealStage.Lost)
                   || (d.ClosedAt != null && d.ClosedAt >= closedSince));
        if (ownerUserId != null) Where(d => d.OwnerUserId == ownerUserId);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            Where(d => d.Title.Contains(s) || d.Customer!.Name.Contains(s));
        }
        Include(nameof(Deal.Customer));
        ApplyOrderByDescending(d => d.Value);
        ReadOnly();
    }
}

public class DealWithCustomerSpec : Specification<Deal>
{
    public DealWithCustomerSpec(int id)
    {
        Where(d => d.Id == id);
        Include(nameof(Deal.Customer));
    }
}

/// <summary>Toàn bộ cơ hội (có thể lọc theo nhân viên) – dùng cho thống kê Dashboard.</summary>
public class DealsForStatsSpec : Specification<Deal>
{
    public DealsForStatsSpec(string? ownerUserId)
    {
        if (ownerUserId != null) Where(d => d.OwnerUserId == ownerUserId);
        Include(nameof(Deal.Customer));
        ReadOnly();
    }
}
