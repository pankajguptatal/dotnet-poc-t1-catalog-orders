namespace ShopLite.Api.Catalog.Contracts;

/// <summary>
/// Allowed values for the <c>sort</c> query parameter of <c>GET /api/products</c> (US-01).
/// A whitelist: user input is matched against these, never turned into SQL directly.
/// </summary>
public static class ProductSortOptions
{
    /// <summary>Name A→Z (default).</summary>
    public const string Name = "name";

    /// <summary>Cheapest first.</summary>
    public const string PriceAscending = "price";

    /// <summary>Most expensive first.</summary>
    public const string PriceDescending = "-price";

    /// <summary>Most recently added first.</summary>
    public const string Newest = "newest";

    /// <summary>Every allowed value, used by the validator and in its error message.</summary>
    public static IReadOnlyList<string> All { get; } = [Name, PriceAscending, PriceDescending, Newest];
}
