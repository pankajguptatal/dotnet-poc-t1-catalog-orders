namespace ShopLite.Api.Orders.Domain;

/// <summary>
/// Where an order is in its life (PRD US-11, TRD §6.2). Stored as text in the database ("Pending").
/// </summary>
/// <remarks>
/// Allowed moves: Pending → Confirmed → Shipped → Delivered; Pending or Confirmed → Cancelled.
/// The rules live in <see cref="Order.CanTransition"/>.
/// </remarks>
public enum OrderStatus
{
    /// <summary>Placed; stock is reserved. The shopper can still cancel.</summary>
    Pending,

    /// <summary>Accepted by the store.</summary>
    Confirmed,

    /// <summary>Handed to the courier.</summary>
    Shipped,

    /// <summary>Received by the shopper. Final.</summary>
    Delivered,

    /// <summary>Cancelled; stock was put back. Final.</summary>
    Cancelled
}
