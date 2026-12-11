using System.ComponentModel.DataAnnotations;
using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;

namespace SaleConnect.PublicApi.Dtos;

public record DealDto(
    int Id, string Title, int CustomerId, string? CustomerName, decimal Value,
    DealStage Stage, string StageName, DateTime? ExpectedCloseDate, DateTime? ClosedAt,
    string? LostReason, string? OwnerUserId, DateTime CreatedAt)
{
    public static DealDto From(Deal d) => new(
        d.Id, d.Title, d.CustomerId, d.Customer?.Name, d.Value,
        d.Stage, d.Stage.GetDisplayName(), d.ExpectedCloseDate, d.ClosedAt,
        d.LostReason, d.OwnerUserId, d.CreatedAt);
}

public record CreateDealRequest(
    [Required(ErrorMessage = "Vui lòng nhập tên cơ hội"), StringLength(200)] string Title,
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn khách hàng")] int CustomerId,
    [Range(0, 1_000_000_000_000)] decimal Value,
    DateTime? ExpectedCloseDate,
    string? OwnerUserId);

/// <summary>Chuyển giai đoạn. Chuyển sang Lost bắt buộc có LostReason.</summary>
public record ChangeStageRequest(DealStage Stage, string? LostReason);

/// <summary>Một cột trên bảng Kanban.</summary>
public record DealColumnDto(DealStage Stage, string StageName, int Count, decimal TotalValue, IReadOnlyList<DealDto> Deals);
