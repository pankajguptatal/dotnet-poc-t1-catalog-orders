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
}
