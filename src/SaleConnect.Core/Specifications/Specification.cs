using System.Linq.Expressions;

namespace SaleConnect.Core.Specifications;

/// <summary>
/// Specification pattern: gói điều kiện lọc, include, sắp xếp, phân trang vào một lớp
/// có tên rõ nghĩa. Infrastructure dịch nó thành truy vấn EF Core (SpecificationEvaluator).
/// </summary>
public abstract class Specification<T>
{
    private readonly List<Expression<Func<T, bool>>> _criteria = new();
    private readonly List<string> _includes = new();

    public IReadOnlyList<Expression<Func<T, bool>>> Criteria => _criteria;
    public IReadOnlyList<string> Includes => _includes;
    public Expression<Func<T, object?>>? OrderBy { get; private set; }
    public Expression<Func<T, object?>>? OrderByDescending { get; private set; }
    public int? Skip { get; private set; }
    public int? Take { get; private set; }
    public bool AsNoTracking { get; private set; }

    protected void Where(Expression<Func<T, bool>> criteria) => _criteria.Add(criteria);

    /// <summary>Include theo đường dẫn, ví dụ "Customer" hoặc "Deals.Customer".</summary>
    protected void Include(string navigationPath) => _includes.Add(navigationPath);

    protected void ApplyOrderBy(Expression<Func<T, object?>> keySelector) => OrderBy = keySelector;
    protected void ApplyOrderByDescending(Expression<Func<T, object?>> keySelector) => OrderByDescending = keySelector;

    protected void ApplyPaging(int page, int pageSize)
    {
        page = Math.Max(1, page);
        Skip = (page - 1) * pageSize;
        Take = pageSize;
    }

    protected void ApplyTake(int take) => Take = take;
    protected void ReadOnly() => AsNoTracking = true;

    /// <summary>Áp dụng các điều kiện lên một IQueryable (dùng chung cho EF và cho unit test).</summary>
    public IQueryable<T> ApplyCriteria(IQueryable<T> query)
    {
        foreach (var c in _criteria) query = query.Where(c);
        return query;
    }
}
