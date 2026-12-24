namespace ShopLite.Api.Common;

/// <summary>Standard paged response: <c>{ items, page, pageSize, totalCount, totalPages }</c> (TRD §5.1).</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}
