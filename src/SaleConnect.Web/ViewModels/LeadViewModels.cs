using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;
using SaleConnect.Core.Specifications;

namespace SaleConnect.Web.ViewModels;

public class LeadFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập họ tên")]
    [StringLength(100, ErrorMessage = "Tối đa 100 ký tự")]
    [Display(Name = "Họ tên")]
    public string FullName { get; set; } = "";

    [StringLength(200)]
    [Display(Name = "Công ty")]
    public string? CompanyName { get; set; }

    [EmailAddress(ErrorMessage = "Email không hợp lệ")]
    [StringLength(150)]
    [Display(Name = "Email")]
    public string? Email { get; set; }

    [RegularExpression(@"^(0|\+84)\d{9,10}$", ErrorMessage = "Số điện thoại không hợp lệ")]
    [Display(Name = "Số điện thoại")]
    public string? Phone { get; set; }

    [Display(Name = "Nguồn")]
    public LeadSource Source { get; set; } = LeadSource.Website;

    [StringLength(1000)]
    [Display(Name = "Ghi chú")]
    public string? Notes { get; set; }

    [Display(Name = "Nhân viên phụ trách")]
    public string? AssignedToUserId { get; set; }

    public List<SelectListItem> Assignees { get; set; } = new();
}

public class LeadIndexViewModel
{
    public string? Search { get; set; }
    public LeadStatus? Status { get; set; }
    public LeadSource? Source { get; set; }
    public string? AssignedTo { get; set; }
    public PagedResult<Lead> Result { get; set; } = null!;
    public IReadOnlyDictionary<string, string> UserNames { get; set; } = new Dictionary<string, string>();
    public List<SelectListItem> Assignees { get; set; } = new();
}

public class LeadDetailsViewModel
{
    public Lead Lead { get; set; } = null!;
    public string AssignedToName { get; set; } = "";
    public List<Activity> Activities { get; set; } = new();
    public List<SelectListItem> Assignees { get; set; } = new();
    public IReadOnlyDictionary<string, string> UserNames { get; set; } = new Dictionary<string, string>();
}

public class ConvertLeadViewModel
{
    public int LeadId { get; set; }
    public string LeadName { get; set; } = "";
    public string? CompanyName { get; set; }

    [Display(Name = "Tạo luôn cơ hội bán hàng")]
    public bool CreateDeal { get; set; } = true;

    [StringLength(200)]
    [Display(Name = "Tên cơ hội")]
    public string? DealTitle { get; set; }

    [Range(0, 1_000_000_000_000, ErrorMessage = "Giá trị không hợp lệ")]
    [Display(Name = "Giá trị dự kiến (VNĐ)")]
    public decimal DealValue { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Ngày dự kiến chốt")]
    public DateTime? ExpectedCloseDate { get; set; }
}
