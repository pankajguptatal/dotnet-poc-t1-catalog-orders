namespace ShopLite.Api.Catalog.Contracts.Stock;

/// <summary>
/// "I need <paramref name="Quantity"/> units of product <paramref name="ProductId"/>": one line of a
/// stock reservation or release request.
/// </summary>
/// <param name="ProductId">The product.</param>
/// <param name="Quantity">Units to reserve or release (positive).</param>
public sealed record StockLine(Guid ProductId, int Quantity);
