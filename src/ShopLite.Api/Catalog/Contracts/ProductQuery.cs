namespace ShopLite.Api.Catalog.Contracts;

/// <summary>
/// Query-string parameters of <c>GET /api/products</c>, bound in one go with <c>[AsParameters]</c>.
/// Every value is optional; missing values fall back to defaults (page 1, default page size, sort by name).
/// </summary>
/// <example>
/// <c>/api/products?search=mouse&amp;categoryId=6f1c...&amp;minPrice=500&amp;maxPrice=2000&amp;sort=-price&amp;page=2&amp;pageSize=10</c>
/// </example>
/// <param name="Search">Text to find in the product name or SKU (case-insensitive, partial match).</param>
/// <param name="CategoryId">Only products in this category.</param>
/// <param name="MinPrice">Lowest price, inclusive.</param>
/// <param name="MaxPrice">Highest price, inclusive.</param>
/// <param name="Sort">One of <see cref="ProductSortOptions.All"/>. Default: name.</param>
/// <param name="Page">1-based page number. Default: 1.</param>
/// <param name="PageSize">Items per page, 1 to Catalog:MaxPageSize. Default: Catalog:DefaultPageSize.</param>
public sealed record ProductQuery(
    string? Search,
    Guid? CategoryId,
    decimal? MinPrice,
    decimal? MaxPrice,
    string? Sort,
    int? Page,
    int? PageSize);
