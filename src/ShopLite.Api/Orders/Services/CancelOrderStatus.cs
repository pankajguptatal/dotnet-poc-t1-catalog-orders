namespace ShopLite.Api.Orders.Services;

/// <summary>Outcome of <see cref="OrderService.CancelMyOrderAsync"/>.</summary>
public enum CancelOrderStatus
{
    /// <summary>Cancelled and stock released (→ 200).</summary>
    Cancelled,

    /// <summary>No such order for this shopper (→ 404).</summary>
    NotFound,

    /// <summary>Not Pending any more, or another request cancelled it first (→ 409).</summary>
    NotCancellable
}
