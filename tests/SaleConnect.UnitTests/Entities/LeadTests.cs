using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;
using SaleConnect.Core.Exceptions;
using Xunit;

namespace SaleConnect.UnitTests.Entities;

public class LeadTests
{
    private static Lead NewLead(string? company = "Công ty ABC")
        => new("Nguyễn Văn A", company, "a@abc.vn", "0912345678", LeadSource.Website, null, "user-1");

    [Fact]
    public void NewLead_HasStatusNew()
        => Assert.Equal(LeadStatus.New, NewLead().Status);

    [Fact]
    public void Create_WithoutEmailAndPhone_Throws()
        => Assert.Throws<DomainException>(() => new Lead("A", null, null, null, LeadSource.Other, null, null));

    [Fact]
    public void ChangeStatus_ToConverted_IsNotAllowed()
        => Assert.Throws<DomainException>(() => NewLead().ChangeStatus(LeadStatus.Converted));

    [Fact]
    public void ConvertedLead_CannotBeEdited()
    {
        var lead = NewLead();
        lead.ConvertTo(new Customer("ABC", CustomerType.Company, null, null, null, null, null, null));

        Assert.True(lead.IsConverted);
        Assert.Throws<DomainException>(() => lead.ChangeStatus(LeadStatus.Contacted));
        Assert.Throws<DomainException>(() => lead.AssignTo("user-2"));
    }

    [Fact]
    public void UnqualifiedLead_CannotBeConverted()
    {
        var lead = NewLead();
        lead.ChangeStatus(LeadStatus.Unqualified);
        Assert.Throws<DomainException>(() =>
            lead.ConvertTo(new Customer("ABC", CustomerType.Company, null, null, null, null, null, null)));
    }
}
