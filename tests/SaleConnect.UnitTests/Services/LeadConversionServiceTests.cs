using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;
using SaleConnect.Core.Services;
using Xunit;

namespace SaleConnect.UnitTests.Services;

public class LeadConversionServiceTests
{
    [Fact]
    public void LeadWithCompany_BecomesCompanyCustomer_WithPrimaryContactAndDeal()
    {
        var lead = new Lead("Nguyễn Văn A", "Công ty ABC", "a@abc.vn", null, LeadSource.Website, null, "sale-1");

        var customer = LeadConversionService.BuildCustomer(lead,
            new ConvertLeadRequest(CreateDeal: true, DealTitle: null, DealValue: 50_000_000, ExpectedCloseDate: null),
            currentUserId: "manager-1");

        Assert.Equal("Công ty ABC", customer.Name);
        Assert.Equal(CustomerType.Company, customer.Type);
        Assert.Equal("sale-1", customer.OwnerUserId); // giữ nhân viên đang phụ trách lead
        Assert.Single(customer.Contacts, c => c.IsPrimary && c.FullName == "Nguyễn Văn A");
        Assert.Equal(50_000_000, Assert.Single(customer.Deals).Value);
    }

    [Fact]
    public void LeadWithoutCompany_BecomesIndividual_NoDealWhenNotRequested()
    {
        var lead = new Lead("Trần Thị B", null, null, "0987654321", LeadSource.Facebook, null, null);

        var customer = LeadConversionService.BuildCustomer(lead,
            new ConvertLeadRequest(false, null, 0, null), currentUserId: "sale-2");

        Assert.Equal(CustomerType.Individual, customer.Type);
        Assert.Equal("sale-2", customer.OwnerUserId); // lead chưa phân công → người chuyển đổi
        Assert.Empty(customer.Deals);
    }
}
