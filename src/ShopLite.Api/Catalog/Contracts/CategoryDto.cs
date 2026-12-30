namespace ShopLite.Api.Catalog.Contracts;

/// <summary>
/// One row of <c>GET /api/categories</c>: a category and how many active products it has (US-06).
/// </summary>
/// <param name="Id">Category id. Use it as <c>categoryId</c> when filtering products.</param>
/// <param name="Name">Category name.</param>
/// <param name="ProductCount">Number of active (not soft-deleted) products in the category.</param>
public sealed record CategoryDto(Guid Id, string Name, int ProductCount);
