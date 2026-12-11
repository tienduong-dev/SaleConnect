namespace SaleConnect.Core.Interfaces;

/// <summary>Gửi email. Core chỉ biết giao diện này; cách gửi (SMTP, lưu file...) do Infrastructure quyết định.</summary>
public interface IEmailSender
{
    Task SendAsync(string toEmail, string toName, string subject, string htmlBody, CancellationToken ct = default);
}
