namespace ShopLite.Api.Catalog.Contracts;

/// <summary>
/// JSON body of <c>POST /api/products</c> (US-04). Validated by <c>CreateProductRequestValidator</c>
/// before the handler runs.
/// </summary>
/// <param name="Sku">3–32 letters, digits or dashes. Stored upper-case. Must be unique.</param>
/// <param name="Name">2–100 characters.</param>
/// <param name="Description">Optional.</param>
/// <param name="Price">Greater than 0, at most 10,00,000, max 2 decimal places.</param>
/// <param name="StockQuantity">0 to 100,000.</param>
/// <param name="CategoryId">Must be an existing category.</param>
/// <param name="ImageUrl">Optional absolute http(s) URL, max 500 characters.</param>
public sealed record CreateProductRequest(
    string Sku,
    string Name,
    string? Description,
    decimal Price,
    int StockQuantity,
    Guid CategoryId,
    string? ImageUrl);
