using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;
using SaleConnect.Core.Exceptions;
using SaleConnect.Core.Interfaces;

namespace SaleConnect.Core.Services;

public record ConvertLeadRequest(bool CreateDeal, string? DealTitle, decimal DealValue, DateTime? ExpectedCloseDate);

public interface ILeadConversionService
{
    Task<Customer> ConvertAsync(int leadId, ConvertLeadRequest request, string currentUserId, CancellationToken ct = default);
}

/// <summary>
/// Chuyển Lead thành Khách hàng: tạo Customer + người liên hệ chính + (tuỳ chọn) cơ hội bán hàng,
/// rồi đánh dấu lead đã chuyển đổi. Tất cả được lưu trong MỘT lần SaveChanges nên đảm bảo tính
/// nguyên tử: hoặc lưu hết, hoặc không lưu gì.
/// </summary>
public class LeadConversionService : ILeadConversionService
{
    private readonly IRepository<Lead> _leadRepository;

    public LeadConversionService(IRepository<Lead> leadRepository)
    {
        _leadRepository = leadRepository;
    }

    public async Task<Customer> ConvertAsync(int leadId, ConvertLeadRequest request, string currentUserId, CancellationToken ct = default)
    {
        var lead = await _leadRepository.GetByIdAsync(leadId, ct)
                   ?? throw new DomainException("Không tìm thấy lead.");

        var customer = BuildCustomer(lead, request, currentUserId);
        lead.ConvertTo(customer);

        await _leadRepository.UpdateAsync(lead, ct); // EF thêm Customer, Contact, Deal + cập nhật Lead
        return customer;
    }

    /// <summary>Tách riêng phần dựng dữ liệu để dễ unit test.</summary>
    public static Customer BuildCustomer(Lead lead, ConvertLeadRequest request, string currentUserId)
    {
        var owner = lead.AssignedToUserId ?? currentUserId;
        var isCompany = !string.IsNullOrWhiteSpace(lead.CompanyName);

        var customer = new Customer(
            name: isCompany ? lead.CompanyName! : lead.FullName,
            type: isCompany ? CustomerType.Company : CustomerType.Individual,
            taxCode: null, email: lead.Email, phone: lead.Phone,
            address: null, industry: null, ownerUserId: owner);

        customer.AddContact(lead.FullName, position: null, lead.Email, lead.Phone, isPrimary: true);

        if (request.CreateDeal)
        {
            var title = string.IsNullOrWhiteSpace(request.DealTitle)
                ? $"Cơ hội từ {customer.Name}"
                : request.DealTitle;
            customer.AddDeal(title, request.DealValue, request.ExpectedCloseDate, owner);
        }
        return customer;
    }
}
