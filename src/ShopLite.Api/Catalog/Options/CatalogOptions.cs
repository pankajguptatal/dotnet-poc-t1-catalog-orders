using System.ComponentModel.DataAnnotations;

namespace ShopLite.Api.Catalog.Options;

/// <summary>Bound from the "Catalog" section of appsettings (options pattern).</summary>
public sealed class CatalogOptions
{
    public const string SectionName = "Catalog";

    [Range(1, 100)]
    public int DefaultPageSize { get; init; } = 20;

    [Range(1, 100)]
    public int MaxPageSize { get; init; } = 50;

    /// <summary>Generated products added at startup in Development, on top of the 50 demo products.</summary>
    [Range(0, 100_000)]
    public int GeneratedProductCount { get; init; }
}
