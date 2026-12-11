namespace SaleConnect.Infrastructure.Reminders;

/// <summary>Cấu hình nhắc lịch – mục "Reminders" trong appsettings.json.</summary>
public class ReminderOptions
{
    public bool Enabled { get; set; } = true;
    /// <summary>Bao lâu quét một lần.</summary>
    public int IntervalMinutes { get; set; } = 5;
    /// <summary>Nhắc trước giờ hẹn bao nhiêu phút.</summary>
    public int LeadTimeMinutes { get; set; } = 60;
    /// <summary>Địa chỉ web để chèn đường dẫn vào email, ví dụ https://localhost:7221.</summary>
    public string AppBaseUrl { get; set; } = "";
}
