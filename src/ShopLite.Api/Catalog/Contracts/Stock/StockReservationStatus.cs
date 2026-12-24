namespace ShopLite.Api.Catalog.Contracts.Stock;

/// <summary>Outcome of a stock reservation attempt.</summary>
public enum StockReservationStatus
{
    /// <summary>Every line was reserved; stock has been reduced.</summary>
    Reserved,

    /// <summary>One or more products don't exist or are inactive. Nothing was reserved.</summary>
    ProductsNotFound,

    /// <summary>One or more lines don't have enough stock. Nothing was reserved.</summary>
    InsufficientStock
}
