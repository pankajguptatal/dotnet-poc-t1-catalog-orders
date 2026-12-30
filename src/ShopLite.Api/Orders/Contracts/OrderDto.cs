using ShopLite.Api.Orders.Domain;

namespace ShopLite.Api.Orders.Contracts;

/// <summary>
/// Full order returned by place, get and cancel (US-08, US-09, US-10).
/// </summary>
/// <param name="Id">Order id (used in URLs).</param>
/// <param name="OrderNumber">Human-readable number, e.g. SL-20261224-7F3A9C.</param>
/// <param name="Status">Pending, Confirmed, Shipped, Delivered or Cancelled (as a string).</param>
/// <param name="Items">The order lines.</param>
/// <param name="TotalAmount">Sum of line totals (INR).</param>
/// <param name="CreatedAt">When it was placed (UTC).</param>
public sealed record OrderDto(
    Guid Id,
    string OrderNumber,
    OrderStatus Status,
    IReadOnlyList<OrderItemDto> Items,
    decimal TotalAmount,
    DateTimeOffset CreatedAt)
{
    /// <summary>Builds the DTO from an order already in memory (used right after placing it).</summary>
    public static OrderDto FromEntity(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        var items = order.Items
            .Select(i => new OrderItemDto(i.ProductId, i.Sku, i.ProductName, i.UnitPrice, i.Quantity, i.LineTotal))
            .ToList();

        return new OrderDto(order.Id, order.OrderNumber, order.Status, items, order.TotalAmount, order.CreatedAt);
    }
}
