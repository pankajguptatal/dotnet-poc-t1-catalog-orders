using ShopLite.Api.Orders.Contracts;
using ShopLite.Api.Orders.Domain;

namespace ShopLite.Api.Orders.Services;

/// <summary>Result of cancelling an order. The endpoint turns <see cref="Status"/> into an HTTP status.</summary>
public sealed class CancelOrderResult
{
    private CancelOrderResult(CancelOrderStatus status, OrderDto? order, OrderStatus? currentStatus)
    {
        Status = status;
        Order = order;
        CurrentStatus = currentStatus;
    }

    /// <summary>What happened.</summary>
    public CancelOrderStatus Status { get; }

    /// <summary>The cancelled order (when <see cref="CancelOrderStatus.Cancelled"/>).</summary>
    public OrderDto? Order { get; }

    /// <summary>The order's status that prevented cancelling (when <see cref="CancelOrderStatus.NotCancellable"/>).</summary>
    public OrderStatus? CurrentStatus { get; }

    /// <summary>Success.</summary>
    public static CancelOrderResult Cancelled(OrderDto order) => new(CancelOrderStatus.Cancelled, order, null);

    /// <summary>No such order for this shopper.</summary>
    public static CancelOrderResult NotFound() => new(CancelOrderStatus.NotFound, null, null);

    /// <summary>Too late to cancel.</summary>
    public static CancelOrderResult NotCancellable(OrderStatus currentStatus) =>
        new(CancelOrderStatus.NotCancellable, null, currentStatus);
}
