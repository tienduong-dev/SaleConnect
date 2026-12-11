using SaleConnect.Core.Services;
using SaleConnect.Core.Utilities;
using Xunit;

namespace SaleConnect.UnitTests.Utilities;

public class MoneyToWordsTests
{
    [Theory]
    [InlineData(0, "Không đồng")]
    [InlineData(15, "Mười lăm đồng")]
    [InlineData(21, "Hai mươi mốt đồng")]
    [InlineData(105, "Một trăm linh năm đồng")]
    [InlineData(1_250_000, "Một triệu hai trăm năm mươi nghìn đồng")]
    [InlineData(1_005_000, "Một triệu không trăm linh năm nghìn đồng")]
    [InlineData(2_000_000_024, "Hai tỷ không trăm hai mươi tư đồng")]
    public void ReadsVietnameseAmount(long amount, string expected)
        => Assert.Equal(expected, MoneyToWords.ToVietnamese(amount));

    [Theory]
    [InlineData(null, "BG-2026-0001")]
    [InlineData("BG-2026-0041", "BG-2026-0042")]
    public void QuoteNumber_Increments(string? last, string expected)
        => Assert.Equal(expected, QuoteService.NextNumber("BG-2026-", last));
}
