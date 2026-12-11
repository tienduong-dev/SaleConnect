using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace SaleConnect.Core.Enums;

public static class EnumExtensions
{
    /// <summary>Lấy tên tiếng Việt khai báo trong [Display(Name = ...)].</summary>
    public static string GetDisplayName(this Enum value)
    {
        var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
        return member?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? value.ToString();
    }

    public static bool IsClosed(this DealStage stage) => stage is DealStage.Won or DealStage.Lost;
}
