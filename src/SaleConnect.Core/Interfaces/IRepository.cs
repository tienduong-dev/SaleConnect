using SaleConnect.Core.Entities;
using SaleConnect.Core.Specifications;

namespace SaleConnect.Core.Interfaces;

/// <summary>
/// Repository chung cho các aggregate root. Truy vấn phức tạp được mô tả bằng Specification
/// nên Core không phụ thuộc EF Core.
/// </summary>
public interface IRepository<T> where T : BaseEntity, IAggregateRoot
{
    Task<T?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<T?> FirstOrDefaultAsync(Specification<T> spec, CancellationToken ct = default);
    Task<List<T>> ListAsync(Specification<T> spec, CancellationToken ct = default);
    Task<int> CountAsync(Specification<T> spec, CancellationToken ct = default);
    Task<T> AddAsync(T entity, CancellationToken ct = default);
    Task UpdateAsync(T entity, CancellationToken ct = default);
    Task DeleteAsync(T entity, CancellationToken ct = default);
}
