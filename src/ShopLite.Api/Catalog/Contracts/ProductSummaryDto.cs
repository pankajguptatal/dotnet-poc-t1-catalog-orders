using ShopLite.Api.Catalog.Domain;

namespace ShopLite.Api.Catalog.Contracts;

/// <summary>
/// One product card in the product list (<c>GET /api/products</c>). Smaller than <see cref="ProductDto"/>:
/// no description, because the list doesn't show it.
/// </summary>
/// <param name="Id">Product id (link to the detail page).</param>
/// <param name="Sku">Unique product code.</param>
/// <param name="Name">Product name.</param>
/// <param name="Price">Price in INR.</param>
/// <param name="StockQuantity">Units available.</param>
/// <param name="StockStatus">InStock, LowStock or OutOfStock (as a string).</param>
/// <param name="CategoryId">Category id.</param>
/// <param name="CategoryName">Category name, shown on the card.</param>
/// <param name="ImageUrl">Optional image link.</param>
public sealed record ProductSummaryDto(
    Guid Id,
    string Sku,
    string Name,
    decimal Price,
    int StockQuantity,
    StockStatus StockStatus,
    Guid CategoryId,
    string CategoryName,
    string? ImageUrl);
