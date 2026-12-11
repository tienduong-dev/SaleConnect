namespace SaleConnect.Core.Entities;

/// <summary>Lớp cơ sở cho mọi thực thể: khoá chính và thời điểm tạo.</summary>
public abstract class BaseEntity
{
    public int Id { get; protected set; }
    public DateTime CreatedAt { get; protected set; } = DateTime.Now;
}
