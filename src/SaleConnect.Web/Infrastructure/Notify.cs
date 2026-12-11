using Microsoft.AspNetCore.Mvc;

namespace SaleConnect.Web.Infrastructure;

/// <summary>Thông báo thành công/lỗi hiển thị một lần ở đầu trang (TempData).</summary>
public static class Notify
{
    public const string SuccessKey = "Success";
    public const string ErrorKey = "Error";

    public static void Success(this Controller c, string message) => c.TempData[SuccessKey] = message;
    public static void Error(this Controller c, string message) => c.TempData[ErrorKey] = message;
}
