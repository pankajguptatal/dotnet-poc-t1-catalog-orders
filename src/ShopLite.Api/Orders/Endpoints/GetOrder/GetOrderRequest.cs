namespace ShopLite.Api.Orders.Endpoints.GetOrder;

/// <summary>Route values of <c>GET /api/orders/{id}</c>. FastEndpoints fills <see cref="Id"/> from the URL.</summary>
public sealed class GetOrderRequest
{
    /// <summary>Order id from the route (property name must match the <c>{id}</c> route parameter).</summary>
    public Guid Id { get; init; }
}
