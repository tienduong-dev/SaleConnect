using SaleConnect.Core.Enums;
using SaleConnect.Core.Exceptions;
using SaleConnect.Core.Interfaces;

namespace SaleConnect.Core.Entities;

/// <summary>
/// Báo giá gửi khách cho một cơ hội bán hàng.
/// Vòng đời: Nháp → Đã gửi khách → Khách đồng ý / Khách từ chối. Chỉ bản Nháp mới được sửa.
/// </summary>
public class Quote : BaseEntity, IAggregateRoot
{
    public string QuoteNumber { get; private set; } = string.Empty;
    public int DealId { get; private set; }
    public Deal? Deal { get; private set; }
    public int CustomerId { get; private set; }
    public Customer? Customer { get; private set; }
    public QuoteStatus Status { get; private set; } = QuoteStatus.Draft;
    public DateTime IssueDate { get; private set; }
    public DateTime ValidUntil { get; private set; }
    public decimal DiscountPercent { get; private set; }
    public decimal VatPercent { get; private set; } = 10;
    public string? Notes { get; private set; }
    public string? CreatedByUserId { get; private set; }
    public DateTime? SentAt { get; private set; }
    public DateTime? RespondedAt { get; private set; }

    private readonly List<QuoteItem> _items = new();
    public IReadOnlyCollection<QuoteItem> Items => _items.AsReadOnly();

    private Quote() { }

    public Quote(string quoteNumber, Deal deal, string? createdByUserId)
    {
        if (string.IsNullOrWhiteSpace(quoteNumber)) throw new DomainException("Thiếu số báo giá.");
        if (deal == null) throw new ArgumentNullException(nameof(deal));
        if (deal.IsClosed) throw new DomainException("Cơ hội đã đóng, không thể lập báo giá mới.");

        QuoteNumber = quoteNumber;
        Deal = deal;
        DealId = deal.Id;
        CustomerId = deal.CustomerId;
        CreatedByUserId = createdByUserId;
        IssueDate = DateTime.Today;
        ValidUntil = DateTime.Today.AddDays(15);
    }

    // ===== Tiền =====
    public decimal SubTotal => _items.Sum(i => i.LineTotal);
    public decimal DiscountAmount => Math.Round(SubTotal * DiscountPercent / 100, 0);
    public decimal AmountBeforeVat => SubTotal - DiscountAmount;
    public decimal VatAmount => Math.Round(AmountBeforeVat * VatPercent / 100, 0);
    public decimal Total => AmountBeforeVat + VatAmount;

    public bool IsEditable => Status == QuoteStatus.Draft;
    public bool IsExpired => Status == QuoteStatus.Sent && ValidUntil.Date < DateTime.Today;

    // ===== Sửa (chỉ khi Nháp) =====
    public void UpdateTerms(DateTime issueDate, DateTime validUntil, decimal discountPercent, decimal vatPercent, string? notes)
    {
        EnsureDraft();
        if (validUntil.Date < issueDate.Date) throw new DomainException("Ngày hết hiệu lực phải sau ngày lập.");
        if (discountPercent is < 0 or > 100) throw new DomainException("Chiết khấu phải từ 0 đến 100%.");
        if (vatPercent is < 0 or > 100) throw new DomainException("Thuế GTGT phải từ 0 đến 100%.");

        IssueDate = issueDate.Date;
        ValidUntil = validUntil.Date;
        DiscountPercent = discountPercent;
        VatPercent = vatPercent;
        Notes = notes?.Trim();
    }

    public QuoteItem AddItem(int? productId, string productName, string unit, decimal unitPrice, decimal quantity)
    {
        EnsureDraft();
        var item = new QuoteItem(productId, productName, unit, unitPrice, quantity);
        _items.Add(item);
        return item;
    }

    public QuoteItem AddProduct(Product product, decimal quantity)
    {
        if (!product.IsActive) throw new DomainException($"Sản phẩm \"{product.Name}\" đã ngừng kinh doanh.");
        return AddItem(product.Id, product.Name, product.Unit, product.UnitPrice, quantity);
    }

    public void RemoveItem(int itemId)
    {
        EnsureDraft();
        var item = _items.FirstOrDefault(i => i.Id == itemId) ?? throw new DomainException("Không tìm thấy dòng báo giá.");
        _items.Remove(item);
    }

    // ===== Vòng đời =====

    /// <summary>Gửi khách: cần ít nhất 1 dòng. Cơ hội đang ở giai đoạn sớm sẽ tự chuyển sang "Gửi báo giá".</summary>
    public void MarkSent()
    {
        EnsureDraft();
        if (_items.Count == 0) throw new DomainException("Báo giá chưa có dòng hàng nào.");
        Status = QuoteStatus.Sent;
        SentAt = DateTime.Now;

        if (Deal is { IsClosed: false } d && d.Stage < DealStage.Proposal)
            d.MoveTo(DealStage.Proposal);
    }

    /// <summary>Khách đồng ý: giá trị cơ hội = tổng báo giá và cơ hội chuyển sang Thành công.</summary>
    public void Accept()
    {
        EnsureSent();
        Status = QuoteStatus.Accepted;
        RespondedAt = DateTime.Now;

        if (Deal is { IsClosed: false } d)
        {
            d.UpdateInfo(d.Title, Total, d.ExpectedCloseDate);
            d.MarkWon();
        }
    }

    /// <summary>Khách từ chối: cơ hội vẫn mở để lập báo giá khác hoặc đánh dấu thất bại.</summary>
    public void Reject()
    {
        EnsureSent();
        Status = QuoteStatus.Rejected;
        RespondedAt = DateTime.Now;
    }

    private void EnsureDraft()
    {
        if (!IsEditable) throw new DomainException("Chỉ sửa được báo giá ở trạng thái Nháp.");
    }

    private void EnsureSent()
    {
        if (Status != QuoteStatus.Sent) throw new DomainException("Chỉ cập nhật phản hồi cho báo giá đã gửi khách.");
    }
}
