using Microsoft.EntityFrameworkCore;
using SaleConnect.Core.Specifications;

namespace SaleConnect.Infrastructure.Data;

/// <summary>Dịch một Specification (Core) thành truy vấn EF Core.</summary>
public static class SpecificationEvaluator
{
    public static IQueryable<T> GetQuery<T>(IQueryable<T> source, Specification<T> spec, bool forCount = false)
        where T : class
    {
        var query = spec.ApplyCriteria(source);
        if (forCount) return query; // đếm thì không cần include/sắp xếp/phân trang

        foreach (var include in spec.Includes)
            query = query.Include(include);

        if (spec.OrderBy != null) query = query.OrderBy(spec.OrderBy);
        else if (spec.OrderByDescending != null) query = query.OrderByDescending(spec.OrderByDescending);

        if (spec.Skip.HasValue) query = query.Skip(spec.Skip.Value);
        if (spec.Take.HasValue) query = query.Take(spec.Take.Value);

        if (spec.AsNoTracking) query = query.AsNoTracking();
        if (spec.Includes.Count > 1) query = query.AsSplitQuery(); // tránh "cartesian explosion"

        return query;
    }
}
