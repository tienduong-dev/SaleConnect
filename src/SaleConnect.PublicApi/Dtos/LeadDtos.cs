using System.ComponentModel.DataAnnotations;
using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;

namespace SaleConnect.PublicApi.Dtos;

public record LeadDto(
    int Id, string FullName, string? CompanyName, string? Email, string? Phone,
    LeadSource Source, string SourceName, LeadStatus Status, string StatusName, string? Notes,
    string? AssignedToUserId, int? ConvertedCustomerId, DateTime CreatedAt)
{
    public static LeadDto From(Lead l) => new(
        l.Id, l.FullName, l.CompanyName, l.Email, l.Phone,
        l.Source, l.Source.GetDisplayName(), l.Status, l.Status.GetDisplayName(), l.Notes,
        l.AssignedToUserId, l.ConvertedCustomerId, l.CreatedAt);
}

/// <summary>Dùng cho cả tạo mới và cập nhật lead.</summary>
public record SaveLeadRequest(
    [Required(ErrorMessage = "Vui lòng nhập họ tên"), StringLength(100)] string FullName,
    [StringLength(200)] string? CompanyName,
    [EmailAddress(ErrorMessage = "Email không hợp lệ")] string? Email,
    [RegularExpression(@"^(0|\+84)\d{9,10}$", ErrorMessage = "Số điện thoại không hợp lệ")] string? Phone,
    LeadSource Source,
    [StringLength(1000)] string? Notes,
    string? AssignedToUserId);

public record ChangeLeadStatusRequest(LeadStatus Status);

public record ConvertLeadApiRequest(bool CreateDeal, string? DealTitle, [Range(0, 1_000_000_000_000)] decimal DealValue, DateTime? ExpectedCloseDate);
