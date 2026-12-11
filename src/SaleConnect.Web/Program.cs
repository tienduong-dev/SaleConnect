using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using SaleConnect.Infrastructure;
using SaleConnect.Infrastructure.Data;
using SaleConnect.Infrastructure.Identity;
using SaleConnect.Web.Infrastructure;
using SaleConnect.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// ===== Đăng ký dịch vụ (Dependency Injection) =====
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddActivityReminders(builder.Configuration); // email nhắc lịch hẹn (chỉ bật ở Web)

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<IUserLookupService, UserLookupService>();
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<ExcelExportService>();
builder.Services.Configure<CompanyInfo>(builder.Configuration.GetSection("Company")); // thông tin in trên báo giá

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()); // chống CSRF cho mọi POST
    options.Filters.Add<DomainExceptionFilter>();                      // bắt lỗi nghiệp vụ chung
});

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});

// Kiểm tra lại cookie mỗi phút: tài khoản bị khoá sẽ bị đăng xuất gần như ngay lập tức
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(1));

var app = builder.Build();

// ===== Tạo CSDL + dữ liệu mẫu khi khởi động =====
using (var scope = app.Services.CreateScope())
{
    var sp = scope.ServiceProvider;
    await DataSeeder.SeedAsync(
        sp.GetRequiredService<AppDbContext>(),
        sp.GetRequiredService<UserManager<ApplicationUser>>(),
        sp.GetRequiredService<RoleManager<IdentityRole>>());
}

// ===== Pipeline xử lý request =====
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Ngôn ngữ vi-VN nhưng dấu thập phân là "." vì ô <input type="number"> của trình duyệt luôn gửi "2.5".
// Nếu giữ mặc định vi-VN (dấu thập phân ","), model binder sẽ đọc "2.5" thành 25.
// Hiển thị tiền vẫn dùng dấu chấm phân cách nghìn qua lớp Format.
var vi = (CultureInfo)CultureInfo.GetCultureInfo("vi-VN").Clone();
vi.NumberFormat.NumberDecimalSeparator = ".";
vi.NumberFormat.NumberGroupSeparator = ",";
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(vi),
    SupportedCultures = new[] { vi },
    SupportedUICultures = new[] { vi }
});

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
