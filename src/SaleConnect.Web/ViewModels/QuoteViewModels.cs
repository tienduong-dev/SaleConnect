using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;
using SaleConnect.Core.Specifications;
using SaleConnect.Web.Infrastructure;

namespace SaleConnect.Web.ViewModels;

public class ProductFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mã")]
    [StringLength(30)]
    [RegularExpression(@"^[A-Za-z0-9\-_]+$", ErrorMessage = "Mã chỉ gồm chữ không dấu, số, - và _")]
    [Display(Name = "Mã sản phẩm")]
    public string Code { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập tên")]
    [StringLength(200)]
    [Display(Name = "Tên sản phẩm / dịch vụ")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập đơn vị tính")]
    [StringLength(50)]
    [Display(Name = "Đơn vị tính")]
    public string Unit { get; set; } = "";

    [Range(0, 100_000_000_000, ErrorMessage = "Đơn giá không hợp lệ")]
    [Display(Name = "Đơn giá (VNĐ)")]
    public decimal UnitPrice { get; set; }

    [StringLength(1000)]
    [Display(Name = "Mô tả")]
    public string? Description { get; set; }
}

public class ProductIndexViewModel
{
    public string? Search { get; set; }
    public bool ShowInactive { get; set; }
    public List<Product> Items { get; set; } = new();
}

public class QuoteIndexViewModel
{
    public string? Search { get; set; }
    public QuoteStatus? Status { get; set; }
    public PagedResult<Quote> Result { get; set; } = null!;
}

public class QuoteTermsViewModel
{
    public int Id { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Ngày lập")]
    public DateTime IssueDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Hiệu lực đến")]
    public DateTime ValidUntil { get; set; }

    [Range(0, 100, ErrorMessage = "Từ 0 đến 100")]
    [Display(Name = "Chiết khấu (%)")]
    public decimal DiscountPercent { get; set; }

    [Range(0, 100, ErrorMessage = "Từ 0 đến 100")]
    [Display(Name = "Thuế GTGT (%)")]
    public decimal VatPercent { get; set; }

    [StringLength(2000)]
    [Display(Name = "Ghi chú / điều khoản")]
    public string? Notes { get; set; }
}

public class QuoteItemFormViewModel
{
    public int QuoteId { get; set; }

    [Display(Name = "Sản phẩm")]
    public int? ProductId { get; set; }

    [StringLength(200)]
    [Display(Name = "Tên hàng hoá (nếu không chọn sản phẩm)")]
    public string? CustomName { get; set; }

    [StringLength(50)]
    [Display(Name = "Đơn vị")]
    public string? Unit { get; set; }

    [Range(0, 100_000_000_000, ErrorMessage = "Đơn giá không hợp lệ")]
    [Display(Name = "Đơn giá")]
    public decimal? UnitPrice { get; set; }

    [Range(0.01, 1_000_000, ErrorMessage = "Số lượng phải lớn hơn 0")]
    [Display(Name = "Số lượng")]
    public decimal Quantity { get; set; } = 1;
}

public class QuoteEditViewModel
{
    public Quote Quote { get; set; } = null!;
    public QuoteTermsViewModel Terms { get; set; } = new();
    public QuoteItemFormViewModel NewItem { get; set; } = new();
    public List<Product> Products { get; set; } = new();
}

public class QuoteDetailsViewModel
{
    public Quote Quote { get; set; } = null!;
    public CompanyInfo Company { get; set; } = new();
    public string OwnerName { get; set; } = "";
    public Contact? PrimaryContact { get; set; }
    public bool CanDelete { get; set; }
}
