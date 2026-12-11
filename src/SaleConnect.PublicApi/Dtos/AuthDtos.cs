using System.ComponentModel.DataAnnotations;

namespace SaleConnect.PublicApi.Dtos;

public record LoginRequest(
    [Required(ErrorMessage = "Vui lòng nhập email"), EmailAddress(ErrorMessage = "Email không hợp lệ")] string Email,
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu")] string Password);

public record LoginResponse(string AccessToken, DateTime ExpiresAtUtc, string FullName, string Email, IList<string> Roles);

public record MeResponse(string Id, string FullName, string Email, IList<string> Roles, bool CanViewAll);
