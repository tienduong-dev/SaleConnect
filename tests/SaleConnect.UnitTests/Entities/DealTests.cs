using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;
using SaleConnect.Core.Exceptions;
using Xunit;

namespace SaleConnect.UnitTests.Entities;

public class DealTests
{
    private static Deal NewDeal()
    {
        var customer = new Customer("ABC", CustomerType.Company, null, null, null, null, null, "user-1");
        return customer.AddDeal("Triển khai CRM", 100_000_000, DateTime.Today.AddDays(30), null);
    }

    [Fact]
    public void NewDeal_StartsAtProspecting_AndInheritsCustomerOwner()
    {
        var deal = NewDeal();
        Assert.Equal(DealStage.Prospecting, deal.Stage);
        Assert.Equal("user-1", deal.OwnerUserId);
    }

    [Fact]
    public void NegativeValue_Throws()
        => Assert.Throws<DomainException>(() => NewDeal().UpdateInfo("X", -1, null));

    [Fact]
    public void MoveToWon_ClosesDeal()
    {
        var deal = NewDeal();
        deal.MoveTo(DealStage.Won);
        Assert.True(deal.IsClosed);
        Assert.NotNull(deal.ClosedAt);
    }

    [Fact]
    public void MoveToLost_WithoutReason_Throws()
        => Assert.Throws<DomainException>(() => NewDeal().MoveTo(DealStage.Lost));

    [Fact]
    public void ClosedDeal_CannotMove_UntilReopened()
    {
        var deal = NewDeal();
        deal.MarkLost("Giá cao");
        Assert.Throws<DomainException>(() => deal.MoveTo(DealStage.Proposal));

        deal.Reopen();
        Assert.Equal(DealStage.Negotiation, deal.Stage);
        Assert.Null(deal.LostReason);
        deal.MoveTo(DealStage.Proposal); // không còn lỗi
    }
}
