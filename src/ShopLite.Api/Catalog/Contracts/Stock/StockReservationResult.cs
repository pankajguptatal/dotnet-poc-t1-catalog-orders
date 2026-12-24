namespace ShopLite.Api.Catalog.Contracts.Stock;

/// <summary>
/// Result of <c>StockService.ReserveAsync</c>. Exactly one of the three lists is filled,
/// depending on <see cref="Status"/>. Use the static factory methods to create one.
/// </summary>
/// <remarks>
/// Expected business outcomes (not enough stock, unknown product) are returned as a result, not thrown
/// as exceptions: they are normal events in a shop, and the caller must handle each one (409, 400...).
/// </remarks>
public sealed class StockReservationResult
{
    private StockReservationResult(
        StockReservationStatus status,
        IReadOnlyList<ReservedStockItem> items,
        IReadOnlyList<StockShortage> shortages,
        IReadOnlyList<Guid> missingProductIds)
    {
        Status = status;
        Items = items;
        Shortages = shortages;
        MissingProductIds = missingProductIds;
    }

    /// <summary>What happened.</summary>
    public StockReservationStatus Status { get; }

    /// <summary>Reserved lines with current name and price (when <see cref="StockReservationStatus.Reserved"/>).</summary>
    public IReadOnlyList<ReservedStockItem> Items { get; }

    /// <summary>Lines without enough stock (when <see cref="StockReservationStatus.InsufficientStock"/>).</summary>
    public IReadOnlyList<StockShortage> Shortages { get; }

    /// <summary>Unknown or inactive products (when <see cref="StockReservationStatus.ProductsNotFound"/>).</summary>
    public IReadOnlyList<Guid> MissingProductIds { get; }

    /// <summary>True when the stock was reserved.</summary>
    public bool IsReserved => Status == StockReservationStatus.Reserved;

    /// <summary>Success: all lines reserved.</summary>
    public static StockReservationResult Reserved(IReadOnlyList<ReservedStockItem> items) =>
        new(StockReservationStatus.Reserved, items, [], []);

    /// <summary>Failure: some lines are short. Nothing was reserved.</summary>
    public static StockReservationResult Insufficient(IReadOnlyList<StockShortage> shortages) =>
        new(StockReservationStatus.InsufficientStock, [], shortages, []);

    /// <summary>Failure: some products don't exist or are inactive. Nothing was reserved.</summary>
    public static StockReservationResult NotFound(IReadOnlyList<Guid> missingProductIds) =>
        new(StockReservationStatus.ProductsNotFound, [], [], missingProductIds);
}
