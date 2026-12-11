using System.Net;
using System.Net.Mail;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SaleConnect.Core.Interfaces;

namespace SaleConnect.Infrastructure.Email;

/// <summary>
/// Gửi email bằng System.Net.Mail. Chế độ "Pickup" ghi email ra file .eml trong thư mục cấu hình,
/// mở bằng Outlook / trình đọc mail để xem – không cần máy chủ SMTP khi phát triển.
/// </summary>
public class SmtpEmailSender : IEmailSender
{
    private readonly EmailOptions _options;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IOptions<EmailOptions> options, ILogger<SmtpEmailSender> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task SendAsync(string toEmail, string toName, string subject, string htmlBody, CancellationToken ct = default)
    {
        using var message = new MailMessage
        {
            From = new MailAddress(_options.FromAddress, _options.FromName, Encoding.UTF8),
            Subject = subject,
            SubjectEncoding = Encoding.UTF8,
            Body = htmlBody,
            BodyEncoding = Encoding.UTF8,
            IsBodyHtml = true
        };
        message.To.Add(new MailAddress(toEmail, toName, Encoding.UTF8));

        using var client = new SmtpClient();
        if (string.Equals(_options.Mode, "Smtp", StringComparison.OrdinalIgnoreCase))
        {
            client.Host = _options.Host;
            client.Port = _options.Port;
            client.EnableSsl = _options.EnableSsl;
            client.Credentials = new NetworkCredential(_options.UserName, _options.Password);
        }
        else
        {
            var dir = Path.GetFullPath(_options.PickupDirectory);
            Directory.CreateDirectory(dir);
            client.DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory;
            client.PickupDirectoryLocation = dir;
        }

        await client.SendMailAsync(message, ct);
        _logger.LogInformation("Đã gửi email \"{Subject}\" tới {Email} (chế độ {Mode})", subject, toEmail, _options.Mode);
    }
}
