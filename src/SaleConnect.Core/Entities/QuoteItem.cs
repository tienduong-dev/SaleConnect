using SaleConnect.Core.Exceptions;

namespace SaleConnect.Core.Entities;

/// <summary>
/// Một dòng báo giá. Tên, đơn vị, đơn giá được SAO CHÉP từ sản phẩm tại thời điểm lập báo giá,
/// nên sau này đổi giá sản phẩm thì báo giá cũ vẫn giữ nguyên số liệu đã gửi khách.
/// </summary>
public class QuoteItem : BaseEntity
{
    public int QuoteId { get; private set; }
    public int? ProductId { get; private set; }
    public string ProductName { get; private set; } = string.Empty;
    public string Unit { get; private set; } = string.Empty;
    public decimal UnitPrice { get; private set; }
    public decimal Quantity { get; private set; }

    public decimal LineTotal => UnitPrice * Quantity;

    private QuoteItem() { }

    internal QuoteItem(int? productId, string productName, string unit, decimal unitPrice, decimal quantity)
    {
        if (string.IsNullOrWhiteSpace(productName)) throw new DomainException("Tên hàng hoá không được để trống.");
        if (string.IsNullOrWhiteSpace(unit)) throw new DomainException("Đơn vị tính không được để trống.");
        if (unitPrice < 0) throw new DomainException("Đơn giá không được âm.");
        if (quantity <= 0) throw new DomainException("Số lượng phải lớn hơn 0.");

        ProductId = productId;
        ProductName = productName.Trim();
        Unit = unit.Trim();
        UnitPrice = unitPrice;
        Quantity = quantity;
    }
}
