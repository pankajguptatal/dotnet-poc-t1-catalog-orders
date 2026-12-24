using ShopLite.Api.Catalog.Contracts.Stock;
using ShopLite.Api.Orders.Contracts;

namespace ShopLite.Api.Orders.Services;

/// <summary>
/// Result of placing an order. The endpoint turns <see cref="Status"/> into an HTTP status.
/// Expected business outcomes are values, not exceptions.
/// </summary>
public sealed class PlaceOrderResult
{
    private PlaceOrderResult(
        PlaceOrderStatus status,
        OrderDto? order,
        IReadOnlyList<StockShortage> shortages,
        IReadOnlyList<Guid> missingProductIds)
    {
        Status = status;
        Order = order;
        Shortages = shortages;
        MissingProductIds = missingProductIds;
    }

    /// <summary>What happened.</summary>
    public PlaceOrderStatus Status { get; }

    /// <summary>The saved order (when <see cref="PlaceOrderStatus.Placed"/>).</summary>
    public OrderDto? Order { get; }

    /// <summary>Short lines (when <see cref="PlaceOrderStatus.InsufficientStock"/>).</summary>
    public IReadOnlyList<StockShortage> Shortages { get; }

    /// <summary>Unknown/inactive products (when <see cref="PlaceOrderStatus.ProductsNotFound"/>).</summary>
    public IReadOnlyList<Guid> MissingProductIds { get; }

    /// <summary>Success.</summary>
    public static PlaceOrderResult Placed(OrderDto order) => new(PlaceOrderStatus.Placed, order, [], []);

    /// <summary>Failure: not enough stock. Nothing was saved or reserved.</summary>
    public static PlaceOrderResult Insufficient(IReadOnlyList<StockShortage> shortages) =>
        new(PlaceOrderStatus.InsufficientStock, null, shortages, []);

    /// <summary>Failure: unknown products. Nothing was saved or reserved.</summary>
    public static PlaceOrderResult NotFound(IReadOnlyList<Guid> missingProductIds) =>
        new(PlaceOrderStatus.ProductsNotFound, null, [], missingProductIds);
}
