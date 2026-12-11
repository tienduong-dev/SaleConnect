namespace SaleConnect.Core.Exceptions;

/// <summary>Lỗi vi phạm quy tắc nghiệp vụ (ví dụ: chuyển giai đoạn cho cơ hội đã đóng).</summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}
