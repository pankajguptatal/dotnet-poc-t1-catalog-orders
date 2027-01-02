using Microsoft.EntityFrameworkCore;
using ShopLite.Api.Catalog.Domain;

namespace ShopLite.Api.Catalog.Data;

/// <summary>
/// Adds a large number of generated products, so paging, search and latency can be tested on
/// realistic data volumes (Week 1 review feedback).
/// </summary>
/// <remarks>
/// <para>
/// Runs after <see cref="CatalogSeeder"/>, whose 50 hand-written products stay as the demo data.
/// The amount comes from <c>Catalog:GeneratedProductCount</c>.
/// </para>
/// <para>
/// Idempotent: generated products have SKUs GEN-000001, GEN-000002... Each run adds only the missing
/// ones. Lowering the setting never deletes products, because orders may refer to them.
/// </para>
/// </remarks>
public static class CatalogBulkSeeder
{
    internal const string SkuPrefix = "GEN-";

    private static readonly string[] Styles =
        ["Classic", "Compact", "Deluxe", "Eco", "Essential", "Premium", "Pro", "Smart", "Travel", "Ultra"];

    private static readonly Dictionary<string, string[]> ItemsByCategory = new()
    {
        ["Electronics"] = ["Mouse", "Keyboard", "Headphones", "Charger", "Speaker", "Webcam"],
        ["Books"] = ["Cookbook", "Travel Guide", "Science Reader", "History Atlas", "Puzzle Book"],
        ["Home & Kitchen"] = ["Kettle", "Frying Pan", "Desk Lamp", "Storage Box", "Water Bottle"],
        ["Sports"] = ["Yoga Mat", "Football", "Racket", "Running Belt", "Gym Bag"],
        ["Stationery"] = ["Notebook", "Gel Pen", "Planner", "Marker Set", "Desk Organizer"]
    };

    /// <summary>Tops up the generated products to <paramref name="targetCount"/>.</summary>
    /// <param name="db">The Catalog DbContext (from a DI scope).</param>
    /// <param name="targetCount">How many generated products should exist. 0 = none.</param>
    /// <param name="now">Current UTC time.</param>
    /// <param name="cancellationToken">Cancels the database calls.</param>
    /// <returns>The number of products added.</returns>
    public static async Task<int> SeedAsync(CatalogDbContext db, int targetCount, DateTimeOffset now, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);

        // IgnoreQueryFilters: soft-deleted products still own their SKU, so they must be counted too.
        var existingCount = await db.Products
            .IgnoreQueryFilters()
            .CountAsync(p => p.Sku.StartsWith(SkuPrefix), cancellationToken);

        if (existingCount >= targetCount)
        {
            return 0;
        }

        var categoryNames = ItemsByCategory.Keys.ToList();
        var categoryIds = await db.Categories
            .Where(c => categoryNames.Contains(c.Name))
            .ToDictionaryAsync(c => c.Name, c => c.Id, cancellationToken);

        for (var number = existingCount + 1; number <= targetCount; number++)
        {
            var categoryName = categoryNames[number % categoryNames.Count];
            db.Products.Add(CreateProduct(number, categoryName, categoryIds[categoryName], now));
        }

        // One SaveChanges = one transaction. EF Core groups the inserts into batches by itself.
        await db.SaveChangesAsync(cancellationToken);
        return targetCount - existingCount;
    }

    /// <summary>
    /// Builds product <paramref name="number"/>. No random values: the same number always gives the
    /// same product, so every developer and every latency measurement uses the same data.
    /// </summary>
    private static Product CreateProduct(int number, string categoryName, Guid categoryId, DateTimeOffset now)
    {
        var items = ItemsByCategory[categoryName];

        // Dividing first makes style and item change at different speeds, which gives varied combinations.
        var item = items[number / ItemsByCategory.Count % items.Length];
        var style = Styles[number / 7 % Styles.Length];

        // One product in 10 is out of stock, one is low (1-5), the rest have plenty.
        // Dividing by 30 first keeps stock independent of category and item, which repeat every 25 or 30
        // numbers. With "number % 10", every generated Mouse was out of stock.
        var stock = (number / 30 % 10) switch
        {
            0 => 0,
            1 => 1 + (number / 7 % Product.LowStockThreshold),
            _ => 10 + (number % 190)
        };

        return new Product(
            sku: $"{SkuPrefix}{number:D6}",
            name: $"{style} {item} {number}",
            price: 99m + (number * 37 % 9900),
            stockQuantity: stock,
            categoryId: categoryId,
            createdAt: now.AddMinutes(-number), // spread out, so sort=newest has a real order
            description: "Generated product for load testing.");
    }
}
