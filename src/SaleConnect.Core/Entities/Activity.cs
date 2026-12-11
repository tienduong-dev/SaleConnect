using SaleConnect.Core.Interfaces;
using SaleConnect.Core.Enums;
using SaleConnect.Core.Exceptions;

namespace SaleConnect.Core.Entities;

/// <summary>Hoạt động chăm sóc: cuộc gọi, email, buổi gặp, ghi chú, việc cần làm.</summary>
public class Activity : BaseEntity, IAggregateRoot
{
    public ActivityType Type { get; private set; }
    public string Subject { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public DateTime? DueDate { get; private set; }
    public bool IsCompleted { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    public int? CustomerId { get; private set; }
    public Customer? Customer { get; private set; }
    public int? LeadId { get; private set; }
    public Lead? Lead { get; private set; }
    public int? DealId { get; private set; }
    public Deal? Deal { get; private set; }

    public string? CreatedByUserId { get; private set; }

    /// <summary>Thời điểm đã gửi email nhắc (null = chưa nhắc). Mỗi hoạt động chỉ nhắc một lần.</summary>
    public DateTime? ReminderSentAt { get; private set; }

    private Activity() { }

    public Activity(ActivityType type, string subject, string? description, DateTime? dueDate,
                    int? customerId, int? leadId, int? dealId, string? createdByUserId)
    {
        if (string.IsNullOrWhiteSpace(subject))
            throw new DomainException("Tiêu đề hoạt động không được để trống.");
        if (customerId is null && leadId is null && dealId is null)
            throw new DomainException("Hoạt động phải gắn với khách hàng, lead hoặc cơ hội.");

        Type = type;
        Subject = subject.Trim();
        Description = description?.Trim();
        DueDate = dueDate;
        CustomerId = customerId;
        LeadId = leadId;
        DealId = dealId;
        CreatedByUserId = createdByUserId;

        // Ghi chú, cuộc gọi, email không hẹn ngày coi như đã làm xong
        if (dueDate is null && type != ActivityType.Task) Complete();
    }

    public bool IsOverdue => !IsCompleted && DueDate.HasValue && DueDate.Value < DateTime.Now;

    /// <summary>Cần nhắc khi: chưa xong, có hẹn, chưa nhắc, và giờ hẹn nằm trong khoảng [now, now + leadTime].</summary>
    public bool NeedsReminder(DateTime now, TimeSpan leadTime)
        => !IsCompleted && ReminderSentAt == null && DueDate.HasValue
           && DueDate.Value >= now && DueDate.Value <= now + leadTime;

    public void MarkReminderSent(DateTime now) => ReminderSentAt = now;

    /// <summary>Đổi giờ hẹn thì cho phép nhắc lại theo giờ mới.</summary>
    public void Reschedule(DateTime? dueDate)
    {
        if (IsCompleted) throw new DomainException("Hoạt động đã hoàn thành, không đổi lịch được.");
        DueDate = dueDate;
        ReminderSentAt = null;
    }

    public void Complete()
    {
        if (IsCompleted) return;
        IsCompleted = true;
        CompletedAt = DateTime.Now;
    }
}
