using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;
using SaleConnect.Core.Exceptions;
using Xunit;

namespace SaleConnect.UnitTests.Entities;

public class QuoteTests
{
    private static (Quote quote, Deal deal) NewQuote()
    {
        var customer = new Customer("ABC", CustomerType.Company, null, null, null, null, null, "sale-1");
        var deal = customer.AddDeal("Triển khai CRM", 1, null, null);
        return (new Quote("BG-2026-0001", deal, "sale-1"), deal);
    }

    [Fact]
    public void Totals_AreCalculated_WithDiscountAndVat()
    {
        var (q, _) = NewQuote();
        q.AddProduct(new Product("CRM-STD", "Gói CRM", "Người dùng/năm", 1_200_000, null), 30); // 36.000.000
        q.AddItem(null, "Triển khai", "Gói", 20_000_000, 1);                                    // 20.000.000
        q.UpdateTerms(DateTime.Today, DateTime.Today.AddDays(10), discountPercent: 10, vatPercent: 10, notes: null);

        Assert.Equal(56_000_000, q.SubTotal);
        Assert.Equal(5_600_000, q.DiscountAmount);
        Assert.Equal(5_040_000, q.VatAmount);
        Assert.Equal(55_440_000, q.Total);
    }

    [Fact]
    public void ProductPrice_IsCopied_IntoQuoteLine()
    {
        var (q, _) = NewQuote();
        var product = new Product("CRM-STD", "Gói CRM", "Người dùng/năm", 1_200_000, null);
        var line = q.AddProduct(product, 1);

        product.Update("CRM-STD", "Gói CRM", "Người dùng/năm", 2_000_000, null); // tăng giá sau khi lập
        Assert.Equal(1_200_000, line.UnitPrice);
    }

    [Fact]
    public void EmptyQuote_CannotBeSent()
        => Assert.Throws<DomainException>(() => NewQuote().quote.MarkSent());

    [Fact]
    public void SentQuote_CannotBeEdited()
    {
        var (q, _) = NewQuote();
        q.AddItem(null, "Triển khai", "Gói", 1_000_000, 1);
        q.MarkSent();
        Assert.Throws<DomainException>(() => q.AddItem(null, "X", "Gói", 1, 1));
    }

    [Fact]
    public void Sending_MovesEarlyDealToProposal()
    {
        var (q, deal) = NewQuote();
        q.AddItem(null, "Triển khai", "Gói", 1_000_000, 1);
        q.MarkSent();
        Assert.Equal(DealStage.Proposal, deal.Stage);
    }

    [Fact]
    public void Accepting_WinsDeal_WithQuoteTotal()
    {
        var (q, deal) = NewQuote();
        q.AddItem(null, "Triển khai", "Gói", 10_000_000, 1);
        q.MarkSent();
        q.Accept();

        Assert.Equal(QuoteStatus.Accepted, q.Status);
        Assert.Equal(DealStage.Won, deal.Stage);
        Assert.Equal(q.Total, deal.Value); // 11.000.000 sau VAT 10%
    }

    [Fact]
    public void DraftQuote_CannotBeAccepted()
        => Assert.Throws<DomainException>(() => NewQuote().quote.Accept());

    [Fact]
    public void InactiveProduct_CannotBeQuoted()
    {
        var (q, _) = NewQuote();
        var p = new Product("OLD", "Gói cũ", "Gói", 1, null);
        p.SetActive(false);
        Assert.Throws<DomainException>(() => q.AddProduct(p, 1));
    }
}
