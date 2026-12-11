using Microsoft.EntityFrameworkCore;
using SaleConnect.Core.Entities;
using SaleConnect.Core.Interfaces;
using SaleConnect.Core.Specifications;

namespace SaleConnect.Infrastructure.Data;

public class EfRepository<T> : IRepository<T> where T : BaseEntity, IAggregateRoot
{
    private readonly AppDbContext _db;

    public EfRepository(AppDbContext db) => _db = db;

    public async Task<T?> GetByIdAsync(int id, CancellationToken ct = default)
        => await _db.Set<T>().FindAsync(new object[] { id }, ct);

    public Task<T?> FirstOrDefaultAsync(Specification<T> spec, CancellationToken ct = default)
        => SpecificationEvaluator.GetQuery(_db.Set<T>(), spec).FirstOrDefaultAsync(ct);

    public Task<List<T>> ListAsync(Specification<T> spec, CancellationToken ct = default)
        => SpecificationEvaluator.GetQuery(_db.Set<T>(), spec).ToListAsync(ct);

    public Task<int> CountAsync(Specification<T> spec, CancellationToken ct = default)
        => SpecificationEvaluator.GetQuery(_db.Set<T>(), spec, forCount: true).CountAsync(ct);

    public async Task<T> AddAsync(T entity, CancellationToken ct = default)
    {
        _db.Set<T>().Add(entity);
        await _db.SaveChangesAsync(ct);
        return entity;
    }

    public async Task UpdateAsync(T entity, CancellationToken ct = default)
    {
        // Thực thể lấy từ chính DbContext này đã được theo dõi (tracked): EF tự phát hiện thay đổi,
        // kể cả các đối tượng con mới thêm (ví dụ Customer tạo khi chuyển đổi Lead).
        if (_db.Entry(entity).State == EntityState.Detached)
            _db.Set<T>().Update(entity);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(T entity, CancellationToken ct = default)
    {
        _db.Set<T>().Remove(entity);
        await _db.SaveChangesAsync(ct);
    }
}
