using ShopLite.Api.Catalog.Domain;

namespace ShopLite.Api.Catalog.Contracts;

/// <summary>
/// Full product details returned by <c>GET /api/products/{id}</c> (US-03).
/// </summary>
/// <remarks>
/// A DTO (data transfer object) is the public shape of the API. We never return the EF entity
/// itself: that would leak internal columns (IsActive, timestamps), risk JSON cycles, and tie the
/// public contract to the database layout.
/// </remarks>
/// <param name="Id">Product id.</param>
/// <param name="Sku">Unique product code, upper-case.</param>
/// <param name="Name">Product name.</param>
/// <param name="Description">Optional longer description.</param>
/// <param name="Price">Price in INR, tax included, 2 decimals.</param>
/// <param name="StockQuantity">Units available right now.</param>
/// <param name="StockStatus">InStock, LowStock (1–5 left) or OutOfStock. Serialized as a string.</param>
/// <param name="Category">The product's category.</param>
/// <param name="ImageUrl">Optional image link.</param>
public sealed record ProductDto(
    Guid Id,
    string Sku,
    string Name,
    string? Description,
    decimal Price,
    int StockQuantity,
    StockStatus StockStatus,
    CategoryRefDto Category,
    string? ImageUrl)
{
    /// <summary>
    /// Builds the DTO from an entity already in memory (used after creating a product).
    /// Read endpoints don't use this: they project straight from the database with <c>Select</c>.
    /// </summary>
    /// <param name="product">The product entity.</param>
    /// <param name="category">Its category (id and name).</param>
    public static ProductDto FromEntity(Product product, CategoryRefDto category)
    {
        ArgumentNullException.ThrowIfNull(product);

        return new ProductDto(
            product.Id,
            product.Sku,
            product.Name,
            product.Description,
            product.Price,
            product.StockQuantity,
            product.StockStatus,
            category,
            product.ImageUrl);
    }
}
