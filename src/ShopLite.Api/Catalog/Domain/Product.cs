using System.Text.RegularExpressions;

namespace ShopLite.Api.Catalog.Domain;

/// <summary>
/// A product for sale. The entity guards its own invariants (PRD US-04): a Product object
/// can never exist with a negative price, negative stock or a malformed SKU.
/// Input validation with friendly per-field messages is done earlier by FluentValidation (T1.19);
/// these checks are the last line of defence.
/// </summary>
public sealed partial class Product
{
    public const int SkuMaxLength = 32;
    public const int NameMinLength = 2;
    public const int NameMaxLength = 100;
    public const int ImageUrlMaxLength = 500;
    public const decimal MaxPrice = 1_000_000m;
    public const int MaxStock = 100_000;
    public const int LowStockThreshold = 5;

    /// <summary>Allowed SKU format after upper-casing: 3–32 letters, digits or dashes.</summary>
    public const string SkuRegexPattern = "^[A-Z0-9-]{3,32}$";

    public Product(
        string sku,
        string name,
        decimal price,
        int stockQuantity,
        Guid categoryId,
        DateTimeOffset createdAt,
        string? description = null,
        string? imageUrl = null)
    {
        Id = Guid.NewGuid();
        Sku = NormalizeSku(sku);
        CategoryId = categoryId;
        IsActive = true;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
        SetDetails(name, description, price, imageUrl);
        StockQuantity = ValidateStock(stockQuantity);
    }

    /// <summary>For EF Core materialisation only.</summary>
    private Product()
    {
    }

    public Guid Id { get; private set; }

    /// <summary>Unique code, stored upper-case. Cannot change after creation (US-05).</summary>
    public string Sku { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public decimal Price { get; private set; }

    public int StockQuantity { get; private set; }

    public Guid CategoryId { get; private set; }

    /// <summary>Navigation property filled by EF Core.</summary>
    public Category Category { get; private set; } = null!;

    public string? ImageUrl { get; private set; }

    /// <summary>False = soft deleted (hidden from shoppers, still referenced by old orders).</summary>
    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public StockStatus StockStatus => GetStockStatus(StockQuantity);

    public static StockStatus GetStockStatus(int stockQuantity) => stockQuantity switch
    {
        <= 0 => StockStatus.OutOfStock,
        <= LowStockThreshold => StockStatus.LowStock,
        _ => StockStatus.InStock
    };

    /// <summary>
    /// True if <paramref name="sku"/> is a valid SKU (case-insensitive, surrounding spaces ignored).
    /// Used by the request validator so the API and the entity apply exactly the same rule.
    /// </summary>
    public static bool IsValidSku(string? sku) =>
        !string.IsNullOrWhiteSpace(sku) && SkuPattern().IsMatch(sku.Trim().ToUpperInvariant());

    /// <summary>Trims and upper-cases a SKU, or throws if it is not valid.</summary>
    public static string NormalizeSku(string sku)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sku);
        var normalized = sku.Trim().ToUpperInvariant();
        if (!SkuPattern().IsMatch(normalized))
        {
            throw new ArgumentException("SKU must be 3-32 characters: letters, digits and dashes.", nameof(sku));
        }

        return normalized;
    }

    public void UpdateDetails(string name, string? description, decimal price, string? imageUrl, Guid categoryId, DateTimeOffset now)
    {
        SetDetails(name, description, price, imageUrl);
        CategoryId = categoryId;
        UpdatedAt = now;
    }

    public void SetStock(int stockQuantity, DateTimeOffset now)
    {
        StockQuantity = ValidateStock(stockQuantity);
        UpdatedAt = now;
    }

    /// <summary>Soft delete (US-05).</summary>
    public void Deactivate(DateTimeOffset now)
    {
        IsActive = false;
        UpdatedAt = now;
    }

    private void SetDetails(string name, string? description, decimal price, string? imageUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var trimmedName = name.Trim();
        if (trimmedName.Length is < NameMinLength or > NameMaxLength)
        {
            throw new ArgumentException($"Name must be {NameMinLength}-{NameMaxLength} characters.", nameof(name));
        }

        if (price <= 0 || price > MaxPrice)
        {
            throw new ArgumentOutOfRangeException(nameof(price), price, $"Price must be greater than 0 and at most {MaxPrice}.");
        }

        if (decimal.Round(price, 2) != price)
        {
            throw new ArgumentException("Price can have at most 2 decimal places.", nameof(price));
        }

        if (imageUrl is { Length: > ImageUrlMaxLength })
        {
            throw new ArgumentException($"Image URL can be at most {ImageUrlMaxLength} characters.", nameof(imageUrl));
        }

        Name = trimmedName;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        Price = price;
        ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim();
    }

    private static int ValidateStock(int stockQuantity) =>
        stockQuantity is < 0 or > MaxStock
            ? throw new ArgumentOutOfRangeException(nameof(stockQuantity), stockQuantity, $"Stock must be 0-{MaxStock}.")
            : stockQuantity;

    [GeneratedRegex(SkuRegexPattern)]
    private static partial Regex SkuPattern();
}
