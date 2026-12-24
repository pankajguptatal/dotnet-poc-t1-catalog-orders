namespace ShopLite.Api.Orders.Endpoints.CancelOrder;

/// <summary>Route values of <c>POST /api/orders/{id}/cancel</c>.</summary>
public sealed class CancelOrderRequest
{
    /// <summary>Order id from the route.</summary>
    public Guid Id { get; init; }
}
