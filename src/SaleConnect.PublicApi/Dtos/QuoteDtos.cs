using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;
using SaleConnect.Core.Utilities;

namespace SaleConnect.PublicApi.Dtos;

public record QuoteItemDto(int Id, int? ProductId, string ProductName, string Unit, decimal UnitPrice, decimal Quantity, decimal LineTotal);

public record QuoteDto(
    int Id, string QuoteNumber, int DealId, string? DealTitle, int CustomerId, string? CustomerName,
    QuoteStatus Status, string StatusName, DateTime IssueDate, DateTime ValidUntil,
    decimal SubTotal, decimal DiscountPercent, decimal DiscountAmount, decimal VatPercent, decimal VatAmount,
    decimal Total, string TotalInWords, IReadOnlyList<QuoteItemDto> Items)
{
    public static QuoteDto From(Quote q) => new(
        q.Id, q.QuoteNumber, q.DealId, q.Deal?.Title, q.CustomerId, q.Customer?.Name,
        q.Status, q.Status.GetDisplayName(), q.IssueDate, q.ValidUntil,
        q.SubTotal, q.DiscountPercent, q.DiscountAmount, q.VatPercent, q.VatAmount,
        q.Total, MoneyToWords.ToVietnamese(q.Total),
        q.Items.OrderBy(i => i.Id)
            .Select(i => new QuoteItemDto(i.Id, i.ProductId, i.ProductName, i.Unit, i.UnitPrice, i.Quantity, i.LineTotal))
            .ToList());
}
