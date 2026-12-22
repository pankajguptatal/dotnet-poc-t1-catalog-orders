namespace ShopLite.Api.Catalog.Domain;

/// <summary>What the shopper sees: "In stock", "Only N left", "Out of stock" (US-01).</summary>
public enum StockStatus
{
    InStock,
    LowStock,
    OutOfStock
}
