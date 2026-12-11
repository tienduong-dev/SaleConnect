using SaleConnect.Core.Entities;
using SaleConnect.Core.Exceptions;
using SaleConnect.Core.Interfaces;
using SaleConnect.Core.Specifications;

namespace SaleConnect.Core.Services;

public interface IQuoteService
{
    Task<Quote> CreateDraftAsync(Deal deal, string currentUserId, CancellationToken ct = default);
}

/// <summary>Tạo báo giá nháp với số báo giá tự tăng theo năm: BG-2026-0001, BG-2026-0002...</summary>
public class QuoteService : IQuoteService
{
    private readonly IRepository<Quote> _quotes;

    public QuoteService(IRepository<Quote> quotes) => _quotes = quotes;

    public async Task<Quote> CreateDraftAsync(Deal deal, string currentUserId, CancellationToken ct = default)
    {
        if (deal.IsClosed) throw new DomainException("Cơ hội đã đóng, không thể lập báo giá mới.");

        var prefix = $"BG-{DateTime.Today.Year}-";
        var last = await _quotes.FirstOrDefaultAsync(new QuotesWithPrefixSpec(prefix), ct);
        var quoteNumber = NextNumber(prefix, last?.QuoteNumber);

        var quote = new Quote(quoteNumber, deal, currentUserId);
        await _quotes.AddAsync(quote, ct);
        return quote;
    }

    /// <summary>"BG-2026-0041" → "BG-2026-0042"; chưa có → "BG-2026-0001".</summary>
    public static string NextNumber(string prefix, string? lastNumber)
    {
        var next = 1;
        if (lastNumber != null && int.TryParse(lastNumber[prefix.Length..], out var n)) next = n + 1;
        return $"{prefix}{next:D4}";
    }
}
