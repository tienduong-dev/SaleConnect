using SaleConnect.Core.Interfaces;
using SaleConnect.Core.Enums;
using SaleConnect.Core.Exceptions;

namespace SaleConnect.Core.Entities;

/// <summary>Cơ hội bán hàng – đi qua các giai đoạn từ Tiếp cận đến Thành công/Thất bại.</summary>
public class Deal : BaseEntity, IAggregateRoot
{
    public string Title { get; private set; } = string.Empty;
    public int CustomerId { get; private set; }
    public Customer? Customer { get; private set; }
    public decimal Value { get; private set; }
    public DealStage Stage { get; private set; } = DealStage.Prospecting;
    public DateTime? ExpectedCloseDate { get; private set; }
    public DateTime? ClosedAt { get; private set; }
    public string? LostReason { get; private set; }
    public string? OwnerUserId { get; private set; }

    private Deal() { }

    internal Deal(string title, decimal value, DateTime? expectedCloseDate, string? ownerUserId)
    {
        UpdateInfo(title, value, expectedCloseDate);
        OwnerUserId = ownerUserId;
    }

    public bool IsClosed => Stage.IsClosed();

    public void UpdateInfo(string title, decimal value, DateTime? expectedCloseDate)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Tên cơ hội không được để trống.");
        if (value < 0)
            throw new DomainException("Giá trị cơ hội không được âm.");
        Title = title.Trim();
        Value = value;
        ExpectedCloseDate = expectedCloseDate;
    }

    public void ChangeOwner(string? userId) => OwnerUserId = userId;

    /// <summary>Chuyển sang giai đoạn đang mở (Tiếp cận → Thương lượng).</summary>
    public void MoveTo(DealStage stage)
    {
        if (stage == DealStage.Won) { MarkWon(); return; }
        if (stage == DealStage.Lost)
            throw new DomainException("Chuyển sang Thất bại cần nhập lý do.");
        EnsureOpen();
        Stage = stage;
    }

    public void MarkWon()
    {
        EnsureOpen();
        Stage = DealStage.Won;
        ClosedAt = DateTime.Now;
    }

    public void MarkLost(string reason)
    {
        EnsureOpen();
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("Vui lòng nhập lý do thất bại.");
        Stage = DealStage.Lost;
        LostReason = reason.Trim();
        ClosedAt = DateTime.Now;
    }

    /// <summary>Mở lại cơ hội đã đóng (về giai đoạn Thương lượng).</summary>
    public void Reopen()
    {
        if (!IsClosed) throw new DomainException("Cơ hội đang mở.");
        Stage = DealStage.Negotiation;
        ClosedAt = null;
        LostReason = null;
    }

    private void EnsureOpen()
    {
        if (IsClosed)
            throw new DomainException("Cơ hội đã đóng, hãy mở lại trước khi chuyển giai đoạn.");
    }
}
