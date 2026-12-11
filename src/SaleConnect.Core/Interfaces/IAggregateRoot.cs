namespace SaleConnect.Core.Interfaces;

/// <summary>
/// Đánh dấu "gốc tổng hợp" (aggregate root). Chỉ những lớp này mới có repository riêng,
/// ví dụ Contact chỉ được thêm/xoá thông qua Customer.
/// </summary>
public interface IAggregateRoot { }
