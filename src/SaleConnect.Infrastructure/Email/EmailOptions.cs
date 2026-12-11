namespace SaleConnect.Infrastructure.Email;

/// <summary>Cấu hình gửi email – mục "Email" trong appsettings.json.</summary>
public class EmailOptions
{
    /// <summary>"Pickup": lưu email thành file .eml (khi phát triển); "Smtp": gửi thật qua máy chủ SMTP.</summary>
    public string Mode { get; set; } = "Pickup";
    public string PickupDirectory { get; set; } = "App_Data/emails";

    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public bool EnableSsl { get; set; } = true;
    public string UserName { get; set; } = "";
    public string Password { get; set; } = "";

    public string FromAddress { get; set; } = "no-reply@saleconnect.vn";
    public string FromName { get; set; } = "SaleConnect";
}
