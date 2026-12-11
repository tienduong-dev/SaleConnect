using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;
using SaleConnect.Core.Interfaces;
using SaleConnect.Core.Specifications;
using SaleConnect.Infrastructure.Identity;

namespace SaleConnect.Infrastructure.Reminders;

/// <summary>
/// Tiến trình chạy nền (BackgroundService): cứ vài phút quét các lịch hẹn sắp đến giờ
/// và gửi email nhắc cho nhân viên đã tạo lịch. Mỗi lịch chỉ nhắc một lần (ReminderSentAt).
/// </summary>
public class ActivityReminderService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ReminderOptions _options;
    private readonly ILogger<ActivityReminderService> _logger;

    public ActivityReminderService(IServiceScopeFactory scopeFactory, IOptions<ReminderOptions> options,
        ILogger<ActivityReminderService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("Nhắc lịch đang tắt (Reminders:Enabled = false).");
            return;
        }

        // Chờ ứng dụng khởi động xong (tạo CSDL, dữ liệu mẫu) rồi mới quét
        await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(Math.Max(1, _options.IntervalMinutes)));
        do
        {
            try
            {
                await SendDueRemindersAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Lỗi một lần quét không được làm dừng cả tiến trình
                _logger.LogError(ex, "Lỗi khi gửi email nhắc lịch");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    public async Task<int> SendDueRemindersAsync(CancellationToken ct)
    {
        // BackgroundService là Singleton còn DbContext là Scoped → tạo scope riêng cho mỗi lần quét
        using var scope = _scopeFactory.CreateScope();
        var activities = scope.ServiceProvider.GetRequiredService<IRepository<Activity>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var email = scope.ServiceProvider.GetRequiredService<IEmailSender>();

        var now = DateTime.Now;
        var due = await activities.ListAsync(
            new ActivitiesDueForReminderSpec(now, now.AddMinutes(_options.LeadTimeMinutes)), ct);

        var sent = 0;
        foreach (var a in due)
        {
            var user = a.CreatedByUserId == null ? null : await users.FindByIdAsync(a.CreatedByUserId);
            if (user?.Email == null || !user.IsActive)
            {
                a.MarkReminderSent(now); // không có người nhận hợp lệ: đánh dấu để không quét lại mãi
                await activities.UpdateAsync(a, ct);
                continue;
            }

            await email.SendAsync(user.Email, user.FullName, BuildSubject(a), BuildBody(a, user.FullName), ct);
            a.MarkReminderSent(now);
            await activities.UpdateAsync(a, ct);
            sent++;
        }

        if (sent > 0) _logger.LogInformation("Đã gửi {Count} email nhắc lịch", sent);
        return sent;
    }

    private static string BuildSubject(Activity a)
        => $"[SaleConnect] Nhắc lịch {a.DueDate:HH:mm dd/MM}: {a.Subject}";

    private string BuildBody(Activity a, string fullName)
    {
        string E(string? s) => WebUtility.HtmlEncode(s ?? "");

        var related = a.Deal?.Title ?? a.Customer?.Name ?? a.Lead?.FullName ?? "";
        var path = a.DealId != null ? $"/Deals/Details/{a.DealId}"
                 : a.CustomerId != null ? $"/Customers/Details/{a.CustomerId}"
                 : a.LeadId != null ? $"/Leads/Details/{a.LeadId}" : "/Activities";
        var link = string.IsNullOrWhiteSpace(_options.AppBaseUrl)
            ? ""
            : $"<p><a href=\"{E(_options.AppBaseUrl.TrimEnd('/') + path)}\">Mở trong SaleConnect</a></p>";

        return $"""
            <div style="font-family:Arial,sans-serif;font-size:14px;color:#0f172a">
              <p>Chào {E(fullName)},</p>
              <p>Bạn có lịch sắp đến giờ:</p>
              <table cellpadding="6" style="border-collapse:collapse;border:1px solid #e2e8f0">
                <tr><td style="color:#64748b">Loại</td><td>{E(a.Type.GetDisplayName())}</td></tr>
                <tr><td style="color:#64748b">Nội dung</td><td><strong>{E(a.Subject)}</strong></td></tr>
                <tr><td style="color:#64748b">Thời gian</td><td>{a.DueDate:HH:mm} ngày {a.DueDate:dd/MM/yyyy}</td></tr>
                <tr><td style="color:#64748b">Liên quan</td><td>{E(related)}</td></tr>
                <tr><td style="color:#64748b">Ghi chú</td><td>{E(a.Description)}</td></tr>
              </table>
              {link}
              <p style="color:#64748b;font-size:12px">Email tự động từ hệ thống SaleConnect.</p>
            </div>
            """;
    }
}
