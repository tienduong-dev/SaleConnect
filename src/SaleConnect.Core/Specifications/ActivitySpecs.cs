using SaleConnect.Core.Entities;

namespace SaleConnect.Core.Specifications;

/// <summary>Việc chưa hoàn thành có hẹn ngày, sắp xếp theo hạn – hiển thị ở Dashboard.</summary>
public class UpcomingActivitiesSpec : Specification<Activity>
{
    public UpcomingActivitiesSpec(string? userId, int take = 8)
    {
        Where(a => !a.IsCompleted && a.DueDate != null);
        if (userId != null) Where(a => a.CreatedByUserId == userId);
        Include(nameof(Activity.Customer));
        Include(nameof(Activity.Lead));
        Include(nameof(Activity.Deal));
        ApplyOrderBy(a => a.DueDate);
        ApplyTake(take);
        ReadOnly();
    }
}

public class ActivitiesOfLeadSpec : Specification<Activity>
{
    public ActivitiesOfLeadSpec(int leadId)
    {
        Where(a => a.LeadId == leadId);
        ApplyOrderByDescending(a => a.CreatedAt);
        ReadOnly();
    }
}

public class ActivitiesOfDealSpec : Specification<Activity>
{
    public ActivitiesOfDealSpec(int dealId)
    {
        Where(a => a.DealId == dealId);
        ApplyOrderByDescending(a => a.CreatedAt);
        ReadOnly();
    }
}

/// <summary>Toàn bộ hoạt động do một nhân viên tạo, kèm đối tượng liên quan.</summary>
public class MyActivitiesSpec : Specification<Activity>
{
    public MyActivitiesSpec(string userId)
    {
        Where(a => a.CreatedByUserId == userId);
        Include(nameof(Activity.Customer));
        Include(nameof(Activity.Lead));
        Include(nameof(Activity.Deal));
        ReadOnly();
    }
}

/// <summary>Hoạt động chưa xong, chưa nhắc, có giờ hẹn trong khoảng [from, to] – dùng cho tiến trình nhắc lịch.</summary>
public class ActivitiesDueForReminderSpec : Specification<Activity>
{
    public ActivitiesDueForReminderSpec(DateTime from, DateTime to)
    {
        Where(a => !a.IsCompleted && a.ReminderSentAt == null && a.DueDate != null
                   && a.DueDate >= from && a.DueDate <= to);
        Include(nameof(Activity.Customer));
        Include(nameof(Activity.Lead));
        Include(nameof(Activity.Deal));
        ApplyOrderBy(a => a.DueDate);
    }
}
