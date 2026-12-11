using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;

namespace SaleConnect.PublicApi.Dtos;

public record ContactDto(int Id, string FullName, string? Position, string? Email, string? Phone, bool IsPrimary)
{
    public static ContactDto From(Contact c) => new(c.Id, c.FullName, c.Position, c.Email, c.Phone, c.IsPrimary);
}

public record CustomerDto(
    int Id, string Name, CustomerType Type, string? TaxCode, string? Email, string? Phone,
    string? Address, string? Industry, string? OwnerUserId, ContactDto? PrimaryContact)
{
    public static CustomerDto From(Customer c)
    {
        var primary = c.Contacts.FirstOrDefault(x => x.IsPrimary);
        return new(c.Id, c.Name, c.Type, c.TaxCode, c.Email, c.Phone, c.Address, c.Industry, c.OwnerUserId,
            primary == null ? null : ContactDto.From(primary));
    }
}

public record CustomerDetailDto(CustomerDto Customer, IReadOnlyList<ContactDto> Contacts, IReadOnlyList<DealDto> Deals);
