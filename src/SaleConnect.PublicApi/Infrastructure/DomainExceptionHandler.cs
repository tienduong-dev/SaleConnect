using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SaleConnect.Core.Exceptions;

namespace SaleConnect.PublicApi.Infrastructure;

/// <summary>
/// Vi phạm quy tắc nghiệp vụ (DomainException) → HTTP 400 dạng ProblemDetails (RFC 7807),
/// ví dụ: { "title": "Yêu cầu không hợp lệ", "detail": "Cơ hội đã đóng...", "status": 400 }.
/// </summary>
public class DomainExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is not DomainException ex) return false; // lỗi khác để handler mặc định trả 500

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Yêu cầu không hợp lệ",
            Detail = ex.Message,
            Instance = context.Request.Path
        };
        context.Response.StatusCode = problem.Status.Value;
        await context.Response.WriteAsJsonAsync(problem, ct);
        return true;
    }
}
