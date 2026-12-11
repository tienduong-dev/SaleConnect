using SaleConnect.Core.Exceptions;
using SaleConnect.Core.Interfaces;

namespace SaleConnect.Core.Entities;

/// <summary>Sản phẩm / dịch vụ trong bảng giá, dùng để lập báo giá.</summary>
public class Product : BaseEntity, IAggregateRoot
{
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Unit { get; private set; } = string.Empty;
    public decimal UnitPrice { get; private set; }
    public string? Description { get; private set; }
    public bool IsActive { get; private set; } = true;

    private Product() { }

    public Product(string code, string name, string unit, decimal unitPrice, string? description)
    {
        Update(code, name, unit, unitPrice, description);
    }

    public void Update(string code, string name, string unit, decimal unitPrice, string? description)
    {
        if (string.IsNullOrWhiteSpace(code)) throw new DomainException("Mã sản phẩm không được để trống.");
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("Tên sản phẩm không được để trống.");
        if (string.IsNullOrWhiteSpace(unit)) throw new DomainException("Đơn vị tính không được để trống.");
        if (unitPrice < 0) throw new DomainException("Đơn giá không được âm.");

        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Unit = unit.Trim();
        UnitPrice = unitPrice;
        Description = description?.Trim();
    }

    /// <summary>Ngừng kinh doanh: không xoá để báo giá cũ vẫn tham chiếu được.</summary>
    public void SetActive(bool active) => IsActive = active;
}
