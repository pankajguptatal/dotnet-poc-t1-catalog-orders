namespace ShopLite.Api.Orders.Services;

/// <summary>Creates human-readable order numbers. An interface so unit tests can use a fixed number.</summary>
public interface IOrderNumberGenerator
{
    /// <summary>Returns a new order number, e.g. <c>SL-20261224-7F3A9C</c>.</summary>
    string Generate();
}
