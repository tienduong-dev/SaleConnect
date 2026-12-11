using System.Reflection;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SaleConnect.Core.Entities;
using SaleConnect.Infrastructure.Identity;

namespace SaleConnect.Infrastructure.Data;

/// <summary>
/// Một DbContext duy nhất chứa cả bảng nghiệp vụ CRM và bảng Identity (khác eShopOnWeb tách 2 CSDL),
/// vì CRM cần liên kết dữ liệu với nhân viên phụ trách.
/// </summary>
public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Lead> Leads => Set<Lead>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Contact> Contacts => Set<Contact>();
    public DbSet<Deal> Deals => Set<Deal>();
    public DbSet<Activity> Activities => Set<Activity>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<QuoteItem> QuoteItems => Set<QuoteItem>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        // Nạp tất cả lớp IEntityTypeConfiguration trong thư mục Data/Config
        builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }
}
