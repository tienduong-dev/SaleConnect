namespace SaleConnect.PublicApi.Auth;

/// <summary>Cấu hình JWT – đọc từ mục "Jwt" trong appsettings.json.</summary>
public class JwtOptions
{
    public string Issuer { get; set; } = "";
    public string Audience { get; set; } = "";
    /// <summary>Khoá bí mật ký token (HMAC-SHA256), tối thiểu 32 ký tự. Khi triển khai thật đặt trong biến môi trường / User Secrets.</summary>
    public string Key { get; set; } = "";
    public int ExpiresInMinutes { get; set; } = 480;
}
