using SaleConnect.Core.Exceptions;

namespace SaleConnect.Core.Entities;

/// <summary>Người liên hệ thuộc một khách hàng (ví dụ: trưởng phòng mua hàng).</summary>
public class Contact : BaseEntity
{
    public int CustomerId { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public string? Position { get; private set; }
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public bool IsPrimary { get; private set; }

    private Contact() { }

    internal Contact(string fullName, string? position, string? email, string? phone, bool isPrimary)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new DomainException("Tên người liên hệ không được để trống.");
        FullName = fullName.Trim();
        Position = position?.Trim();
        Email = email?.Trim();
        Phone = phone?.Trim();
        IsPrimary = isPrimary;
    }

    internal void SetPrimary(bool value) => IsPrimary = value;
}
