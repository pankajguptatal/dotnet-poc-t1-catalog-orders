namespace ShopLite.Api.Orders.Services;

/// <summary>Outcome of <see cref="OrderService.PlaceOrderAsync"/>.</summary>
public enum PlaceOrderStatus
{
    /// <summary>Stock reserved and order saved (→ 201).</summary>
    Placed,

    /// <summary>Some products don't exist or are inactive (→ 404).</summary>
    ProductsNotFound,

    /// <summary>Not enough stock for some lines (→ 409).</summary>
    InsufficientStock
}
