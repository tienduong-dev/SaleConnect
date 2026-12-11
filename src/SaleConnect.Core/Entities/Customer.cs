using SaleConnect.Core.Interfaces;
using SaleConnect.Core.Enums;
using SaleConnect.Core.Exceptions;

namespace SaleConnect.Core.Entities;

/// <summary>Khách hàng chính thức (doanh nghiệp hoặc cá nhân).</summary>
public class Customer : BaseEntity, IAggregateRoot
{
    public string Name { get; private set; } = string.Empty;
    public CustomerType Type { get; private set; }
    public string? TaxCode { get; private set; }
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public string? Address { get; private set; }
    public string? Industry { get; private set; }
    public string? OwnerUserId { get; private set; }

    private readonly List<Contact> _contacts = new();
    public IReadOnlyCollection<Contact> Contacts => _contacts.AsReadOnly();

    private readonly List<Deal> _deals = new();
    public IReadOnlyCollection<Deal> Deals => _deals.AsReadOnly();

    private readonly List<Activity> _activities = new();
    public IReadOnlyCollection<Activity> Activities => _activities.AsReadOnly();

    private Customer() { } // cho EF Core

    public Customer(string name, CustomerType type, string? taxCode, string? email, string? phone,
                    string? address, string? industry, string? ownerUserId)
    {
        UpdateInfo(name, type, taxCode, email, phone, address, industry);
        OwnerUserId = ownerUserId;
    }

    public void UpdateInfo(string name, CustomerType type, string? taxCode, string? email, string? phone,
                           string? address, string? industry)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Tên khách hàng không được để trống.");
        Name = name.Trim();
        Type = type;
        TaxCode = taxCode?.Trim();
        Email = email?.Trim();
        Phone = phone?.Trim();
        Address = address?.Trim();
        Industry = industry?.Trim();
    }

    public void ChangeOwner(string? userId) => OwnerUserId = userId;

    public Contact AddContact(string fullName, string? position, string? email, string? phone, bool isPrimary)
    {
        // Lần đầu thêm người liên hệ thì tự làm người liên hệ chính
        if (_contacts.Count == 0) isPrimary = true;
        if (isPrimary)
            foreach (var c in _contacts) c.SetPrimary(false);

        var contact = new Contact(fullName, position, email, phone, isPrimary);
        _contacts.Add(contact);
        return contact;
    }

    public void RemoveContact(int contactId)
    {
        var contact = _contacts.FirstOrDefault(c => c.Id == contactId)
                      ?? throw new DomainException("Không tìm thấy người liên hệ.");
        _contacts.Remove(contact);
        if (contact.IsPrimary && _contacts.Count > 0)
            _contacts[0].SetPrimary(true);
    }

    public Deal AddDeal(string title, decimal value, DateTime? expectedCloseDate, string? ownerUserId)
    {
        var deal = new Deal(title, value, expectedCloseDate, ownerUserId ?? OwnerUserId);
        _deals.Add(deal);
        return deal;
    }
}
