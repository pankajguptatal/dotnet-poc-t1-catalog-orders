namespace ShopLite.Api.Catalog.Contracts.Stock;

/// <summary>
/// A successfully reserved line, with the product's current SKU, name and price.
/// Orders copies these into the order as a snapshot, so the client never decides the price.
/// </summary>
/// <param name="ProductId">The product.</param>
/// <param name="Sku">Product code at the time of reservation.</param>
/// <param name="Name">Product name at the time of reservation.</param>
/// <param name="UnitPrice">Price per unit at the time of reservation (INR).</param>
/// <param name="Quantity">Units reserved.</param>
public sealed record ReservedStockItem(Guid ProductId, string Sku, string Name, decimal UnitPrice, int Quantity);
