using ShopLite.Api.Orders.Domain;

namespace ShopLite.Api.Orders.Contracts;

/// <summary>One row of "My orders" (<c>GET /api/orders</c>): no line details, just the overview.</summary>
/// <param name="Id">Order id (link to the detail page).</param>
/// <param name="OrderNumber">Human-readable number.</param>
/// <param name="Status">Current status.</param>
/// <param name="ItemCount">Number of lines in the order.</param>
/// <param name="TotalAmount">Order total (INR).</param>
/// <param name="CreatedAt">When it was placed (UTC).</param>
public sealed record OrderSummaryDto(
    Guid Id,
    string OrderNumber,
    OrderStatus Status,
    int ItemCount,
    decimal TotalAmount,
    DateTimeOffset CreatedAt);
