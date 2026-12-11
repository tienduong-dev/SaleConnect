using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaleConnect.Core.Interfaces;
using SaleConnect.Core.Services;
using SaleConnect.Infrastructure.Data;
using SaleConnect.Infrastructure.Email;
using SaleConnect.Infrastructure.Identity;
using SaleConnect.Infrastructure.Reminders;

namespace SaleConnect.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Đăng ký CSDL, Identity, Repository và các service nghiệp vụ.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Thiếu chuỗi kết nối 'DefaultConnection' trong appsettings.json.");

        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));

        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.Password.RequiredLength = 6;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = false;
                options.User.RequireUniqueEmail = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders()
            .AddErrorDescriber<VietnameseIdentityErrorDescriber>();

        services.AddScoped<IUserClaimsPrincipalFactory<ApplicationUser>, AppClaimsPrincipalFactory>();

        services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>));
        services.AddScoped<ILeadConversionService, LeadConversionService>();
        services.AddScoped<IQuoteService, QuoteService>();

        services.Configure<EmailOptions>(configuration.GetSection("Email"));
        services.AddScoped<IEmailSender, SmtpEmailSender>();

        return services;
    }

    /// <summary>
    /// Bật tiến trình nhắc lịch qua email. Chỉ gọi ở MỘT ứng dụng (SaleConnect.Web),
    /// để không gửi trùng khi Web và API chạy cùng lúc.
    /// </summary>
    public static IServiceCollection AddActivityReminders(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ReminderOptions>(configuration.GetSection("Reminders"));
        services.AddHostedService<ActivityReminderService>();
        return services;
    }
}
