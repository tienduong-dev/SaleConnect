using SaleConnect.Core.Interfaces;
using SaleConnect.Core.Enums;
using SaleConnect.Core.Exceptions;

namespace SaleConnect.Core.Entities;

/// <summary>Khách hàng tiềm năng – người/doanh nghiệp mới quan tâm, chưa mua hàng.</summary>
public class Lead : BaseEntity, IAggregateRoot
{
    public string FullName { get; private set; } = string.Empty;
    public string? CompanyName { get; private set; }
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public LeadSource Source { get; private set; }
    public LeadStatus Status { get; private set; } = LeadStatus.New;
    public string? Notes { get; private set; }
    public string? AssignedToUserId { get; private set; }

    public int? ConvertedCustomerId { get; private set; }
    public Customer? ConvertedCustomer { get; private set; }
    public DateTime? ConvertedAt { get; private set; }

    private Lead() { } // cho EF Core

    public Lead(string fullName, string? companyName, string? email, string? phone,
                LeadSource source, string? notes, string? assignedToUserId)
    {
        UpdateInfo(fullName, companyName, email, phone, source, notes);
        AssignedToUserId = assignedToUserId;
    }

    public bool IsConverted => Status == LeadStatus.Converted;

    public void UpdateInfo(string fullName, string? companyName, string? email, string? phone,
                           LeadSource source, string? notes)
    {
        EnsureNotConverted();
        if (string.IsNullOrWhiteSpace(fullName))
            throw new DomainException("Họ tên không được để trống.");
        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(phone))
            throw new DomainException("Cần có ít nhất email hoặc số điện thoại.");

        FullName = fullName.Trim();
        CompanyName = companyName?.Trim();
        Email = email?.Trim();
        Phone = phone?.Trim();
        Source = source;
        Notes = notes?.Trim();
    }

    public void AssignTo(string? userId)
    {
        EnsureNotConverted();
        AssignedToUserId = userId;
    }

    public void ChangeStatus(LeadStatus status)
    {
        EnsureNotConverted();
        if (status == LeadStatus.Converted)
            throw new DomainException("Hãy dùng chức năng \"Chuyển thành khách hàng\".");
        Status = status;
    }

    /// <summary>Gắn khách hàng mới tạo vào lead và đánh dấu đã chuyển đổi.</summary>
    public void ConvertTo(Customer customer)
    {
        EnsureNotConverted();
        if (Status == LeadStatus.Unqualified)
            throw new DomainException("Lead đã bị đánh giá không phù hợp, không thể chuyển đổi.");

        ConvertedCustomer = customer ?? throw new ArgumentNullException(nameof(customer));
        Status = LeadStatus.Converted;
        ConvertedAt = DateTime.Now;
    }

    private void EnsureNotConverted()
    {
        if (IsConverted)
            throw new DomainException("Lead đã chuyển thành khách hàng, không thể chỉnh sửa.");
    }
}
