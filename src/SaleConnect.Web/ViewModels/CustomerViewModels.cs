using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;
using SaleConnect.Core.Specifications;

namespace SaleConnect.Web.ViewModels;

public class CustomerFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên khách hàng")]
    [StringLength(200)]
    [Display(Name = "Tên khách hàng")]
    public string Name { get; set; } = "";

    [Display(Name = "Loại khách hàng")]
    public CustomerType Type { get; set; } = CustomerType.Company;

    [RegularExpression(@"^\d{10}(-\d{3})?$", ErrorMessage = "Mã số thuế gồm 10 số (hoặc 10 số-3 số)")]
    [Display(Name = "Mã số thuế")]
    public string? TaxCode { get; set; }

    [EmailAddress(ErrorMessage = "Email không hợp lệ")]
    [Display(Name = "Email")]
    public string? Email { get; set; }

    [RegularExpression(@"^(0|\+84)\d{9,10}$", ErrorMessage = "Số điện thoại không hợp lệ")]
    [Display(Name = "Số điện thoại")]
    public string? Phone { get; set; }

    [StringLength(300)]
    [Display(Name = "Địa chỉ")]
    public string? Address { get; set; }

    [StringLength(100)]
    [Display(Name = "Lĩnh vực")]
    public string? Industry { get; set; }

    [Display(Name = "Nhân viên phụ trách")]
    public string? OwnerUserId { get; set; }

    public List<SelectListItem> Owners { get; set; } = new();
}

public class CustomerIndexViewModel
{
    public string? Search { get; set; }
    public CustomerType? Type { get; set; }
    public PagedResult<Customer> Result { get; set; } = null!;
    public IReadOnlyDictionary<string, string> UserNames { get; set; } = new Dictionary<string, string>();
}

public class CustomerDetailsViewModel
{
    public Customer Customer { get; set; } = null!;
    public string OwnerName { get; set; } = "";
    public IReadOnlyDictionary<string, string> UserNames { get; set; } = new Dictionary<string, string>();
    public List<SelectListItem> Owners { get; set; } = new();
}

public class ContactFormViewModel
{
    public int CustomerId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập họ tên")]
    [StringLength(100)]
    [Display(Name = "Họ tên")]
    public string FullName { get; set; } = "";

    [StringLength(100)]
    [Display(Name = "Chức vụ")]
    public string? Position { get; set; }

    [EmailAddress(ErrorMessage = "Email không hợp lệ")]
    [Display(Name = "Email")]
    public string? Email { get; set; }

    [RegularExpression(@"^(0|\+84)\d{9,10}$", ErrorMessage = "Số điện thoại không hợp lệ")]
    [Display(Name = "Số điện thoại")]
    public string? Phone { get; set; }

    [Display(Name = "Người liên hệ chính")]
    public bool IsPrimary { get; set; }
}
