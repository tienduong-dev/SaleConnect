using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;

namespace SaleConnect.Web.ViewModels;

public class DealFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên cơ hội")]
    [StringLength(200)]
    [Display(Name = "Tên cơ hội")]
    public string Title { get; set; } = "";

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn khách hàng")]
    [Display(Name = "Khách hàng")]
    public int CustomerId { get; set; }

    [Range(0, 1_000_000_000_000, ErrorMessage = "Giá trị không hợp lệ")]
    [Display(Name = "Giá trị (VNĐ)")]
    public decimal Value { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Ngày dự kiến chốt")]
    public DateTime? ExpectedCloseDate { get; set; }

    [Display(Name = "Nhân viên phụ trách")]
    public string? OwnerUserId { get; set; }

    public List<SelectListItem> Customers { get; set; } = new();
    public List<SelectListItem> Owners { get; set; } = new();
}

public class DealCardViewModel
{
    public int Id { get; init; }
    public string Title { get; init; } = "";
    public int CustomerId { get; init; }
    public string CustomerName { get; init; } = "";
    public decimal Value { get; init; }
    public DateTime? ExpectedCloseDate { get; init; }
    public string OwnerName { get; init; } = "";
    public bool IsClosed { get; init; }
    public bool IsOverdue => !IsClosed && ExpectedCloseDate.HasValue && ExpectedCloseDate.Value.Date < DateTime.Today;
}

public class DealColumnViewModel
{
    public DealStage Stage { get; init; }
    public List<DealCardViewModel> Cards { get; init; } = new();
    public decimal TotalValue => Cards.Sum(c => c.Value);
}

public class DealBoardViewModel
{
    public string? Search { get; set; }
    public string? OwnerId { get; set; }
    public List<DealColumnViewModel> Columns { get; set; } = new();
    public List<SelectListItem> Owners { get; set; } = new();
    public bool CanFilterOwner { get; set; }
}

public class DealDetailsViewModel
{
    public Deal Deal { get; set; } = null!;
    public List<Quote> Quotes { get; set; } = new();
    public string OwnerName { get; set; } = "";
    public List<Activity> Activities { get; set; } = new();
    public IReadOnlyDictionary<string, string> UserNames { get; set; } = new Dictionary<string, string>();
}
