using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using SaleConnect.Core.Exceptions;

namespace SaleConnect.Web.Infrastructure;

/// <summary>
/// Bắt DomainException (vi phạm quy tắc nghiệp vụ) ở mọi action: hiện thông báo lỗi
/// rồi quay lại trang trước, thay vì trang lỗi 500. Request AJAX nhận JSON 400.
/// </summary>
public class DomainExceptionFilter : IExceptionFilter
{
    private readonly ITempDataDictionaryFactory _tempDataFactory;

    public DomainExceptionFilter(ITempDataDictionaryFactory tempDataFactory) => _tempDataFactory = tempDataFactory;

    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not DomainException ex) return;

        var request = context.HttpContext.Request;
        if (request.Headers.XRequestedWith == "XMLHttpRequest")
        {
            context.Result = new BadRequestObjectResult(new { message = ex.Message });
        }
        else
        {
            _tempDataFactory.GetTempData(context.HttpContext)[Notify.ErrorKey] = ex.Message;
            var referer = request.Headers.Referer.ToString();
            context.Result = new RedirectResult(string.IsNullOrEmpty(referer) ? "/" : referer);
        }
        context.ExceptionHandled = true;
    }
}
