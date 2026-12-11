using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;
using Xunit;

namespace SaleConnect.UnitTests.Entities;

public class CustomerTests
{
    [Fact]
    public void FirstContact_BecomesPrimary()
    {
        var c = new Customer("ABC", CustomerType.Company, null, null, null, null, null, null);
        var contact = c.AddContact("Chị Hồng", "Trưởng phòng", null, "0912000111", isPrimary: false);
        Assert.True(contact.IsPrimary);
    }

    [Fact]
    public void OnlyOnePrimaryContact()
    {
        var c = new Customer("ABC", CustomerType.Company, null, null, null, null, null, null);
        c.AddContact("A", null, null, null, true);
        c.AddContact("B", null, null, null, true);
        Assert.Single(c.Contacts, x => x.IsPrimary);
        Assert.Equal("B", c.Contacts.Single(x => x.IsPrimary).FullName);
    }
}
