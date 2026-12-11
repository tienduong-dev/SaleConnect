namespace SaleConnect.Web.Infrastructure;

/// <summary>Thông tin công ty in trên báo giá – đọc từ mục "Company" trong appsettings.json.</summary>
public class CompanyInfo
{
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string TaxCode { get; set; } = "";
}
