namespace ShopLite.Api.Orders.Endpoints.PlaceOrder;

/// <summary>
/// JSON body of <c>POST /api/orders</c> (US-08), e.g.
/// <c>{ "items": [ { "productId": "0b7e...", "quantity": 2 } ] }</c>.
/// </summary>
/// <remarks>The client sends only ids and quantities. Prices always come from Catalog on the server.</remarks>
public sealed class PlaceOrderRequest
{
    /// <summary>1 to 20 lines. Duplicate product ids are merged by the server.</summary>
    public IReadOnlyList<PlaceOrderLineRequest> Items { get; init; } = [];
}
