namespace ShopLite.Api.Orders.Contracts;

/// <summary>One line of an order in API responses (prices are the snapshot taken at purchase time).</summary>
/// <param name="ProductId">The product ordered.</param>
/// <param name="Sku">Product code at purchase time.</param>
/// <param name="ProductName">Product name at purchase time.</param>
/// <param name="UnitPrice">Price per unit paid (INR).</param>
/// <param name="Quantity">Units ordered.</param>
/// <param name="LineTotal">UnitPrice × Quantity.</param>
public sealed record OrderItemDto(
    Guid ProductId,
    string Sku,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);
