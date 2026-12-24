namespace ShopLite.Api.Orders.Endpoints.PlaceOrder;

/// <summary>One line of <see cref="PlaceOrderRequest"/>: which product and how many. Deliberately no price.</summary>
public sealed class PlaceOrderLineRequest
{
    /// <summary>The product to buy.</summary>
    public Guid ProductId { get; init; }

    /// <summary>Units, 1 to 100.</summary>
    public int Quantity { get; init; }
}
