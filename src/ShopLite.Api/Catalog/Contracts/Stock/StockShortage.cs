namespace ShopLite.Api.Catalog.Contracts.Stock;

/// <summary>
/// A line that could not be reserved because there isn't enough stock (US-08 returns these in the 409).
/// </summary>
/// <param name="ProductId">The product.</param>
/// <param name="Requested">Units asked for.</param>
/// <param name="Available">Units actually in stock right now.</param>
public sealed record StockShortage(Guid ProductId, int Requested, int Available);
