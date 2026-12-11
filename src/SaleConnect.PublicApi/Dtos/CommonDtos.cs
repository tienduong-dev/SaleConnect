namespace SaleConnect.PublicApi.Dtos;

/// <summary>Kết quả có phân trang.</summary>
public record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalItems)
{
    public int TotalPages => (int)Math.Ceiling(TotalItems / (double)PageSize);
}
