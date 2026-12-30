using Microsoft.EntityFrameworkCore;
using ShopLite.Api.Catalog.Domain;

namespace ShopLite.Api.Catalog.Data;

/// <summary>
/// Fills an empty catalog with demo data: 5 categories and 50 products (PRD §4.1, US-06).
/// </summary>
/// <remarks>
/// <para>
/// The data deliberately includes every stock situation so the demo can show all of them:
/// plenty in stock, "Only N left" (stock 1–5) and "Out of stock" (stock 0).
/// </para>
/// <para>
/// Products are created through the real <see cref="Product"/> constructor, so the same business
/// rules (positive price, valid SKU...) apply to seed data as to data created through the API.
/// </para>
/// <para>
/// Idempotent: if any category already exists, it does nothing. Running it 100 times seeds once.
/// Called at startup in Development only (see <see cref="CatalogDatabaseInitializer"/>).
/// </para>
/// </remarks>
public static class CatalogSeeder
{
    private const string Electronics = "Electronics";
    private const string Books = "Books";
    private const string HomeAndKitchen = "Home & Kitchen";
    private const string Sports = "Sports";
    private const string Stationery = "Stationery";

    /// <summary>Category names, in the order they are created.</summary>
    private static readonly string[] CategoryNames = [Electronics, Books, HomeAndKitchen, Sports, Stationery];

    /// <summary>
    /// Demo products: SKU, name, price in INR, stock, category name, optional description.
    /// Stock values 0 and 1–5 are intentional (out-of-stock and low-stock demos).
    /// </summary>
    private static readonly (string Sku, string Name, decimal Price, int Stock, string Category, string? Description)[] SeedProducts =
    [
        // Electronics
        ("EL-MOUSE-001", "Wireless Mouse", 799m, 40, Electronics, "2.4 GHz wireless, silent clicks"),
        ("EL-KB-001", "Mechanical Keyboard", 3499m, 3, Electronics, "Blue switches, full size"),
        ("EL-HEAD-001", "Noise Cancelling Headphones", 7999m, 12, Electronics, "Over-ear, 30-hour battery"),
        ("EL-USB-001", "USB-C Hub 7-in-1", 1899m, 25, Electronics, "HDMI, 3x USB-A, SD, microSD, PD charging"),
        ("EL-SSD-001", "Portable SSD 1TB", 6499m, 0, Electronics, "USB 3.2, up to 1050 MB/s"),
        ("EL-CAM-001", "Full HD Webcam", 2299m, 8, Electronics, "1080p with dual microphones"),
        ("EL-PWR-001", "Power Bank 20000mAh", 1599m, 60, Electronics, "Fast charging, two outputs"),
        ("EL-SPK-001", "Bluetooth Speaker", 2499m, 5, Electronics, "Water resistant, 12-hour playback"),
        ("EL-MON-001", "27-inch 4K Monitor", 24999m, 4, Electronics, "IPS panel, USB-C input"),
        ("EL-CHG-001", "65W GaN Charger", 1999m, 30, Electronics, "Charges laptop and phone together"),

        // Books
        ("BK-CLEAN-001", "Clean Code", 450m, 0, Books, "Robert C. Martin"),
        ("BK-DDD-001", "Domain-Driven Design", 1899m, 6, Books, "Eric Evans"),
        ("BK-PRAG-001", "The Pragmatic Programmer", 699m, 15, Books, "Hunt and Thomas, 20th anniversary edition"),
        ("BK-DDIA-001", "Designing Data-Intensive Applications", 1499m, 2, Books, "Martin Kleppmann"),
        ("BK-REF-001", "Refactoring", 999m, 9, Books, "Martin Fowler, 2nd edition"),
        ("BK-CSHARP-001", "C# in Depth", 1299m, 11, Books, "Jon Skeet"),
        ("BK-EFC-001", "Entity Framework Core in Action", 1599m, 7, Books, "Jon P Smith"),
        ("BK-PHX-001", "The Phoenix Project", 599m, 20, Books, "A novel about IT and DevOps"),
        ("BK-ATOM-001", "Atomic Habits", 399m, 50, Books, "James Clear"),
        ("BK-DEEP-001", "Deep Work", 349m, 1, Books, "Cal Newport"),

        // Home & Kitchen
        ("HK-KETL-001", "Electric Kettle 1.5L", 1299m, 18, HomeAndKitchen, "Stainless steel, auto shut-off"),
        ("HK-PAN-001", "Non-stick Frying Pan 28cm", 999m, 22, HomeAndKitchen, "Induction compatible"),
        ("HK-MIX-001", "Mixer Grinder 750W", 3299m, 5, HomeAndKitchen, "3 jars"),
        ("HK-BTL-001", "Steel Water Bottle 1L", 549m, 75, HomeAndKitchen, "Keeps water cold for 24 hours"),
        ("HK-AIR-001", "Air Fryer 4L", 5499m, 0, HomeAndKitchen, "Digital controls, 8 presets"),
        ("HK-KNF-001", "Chef Knife 8-inch", 1199m, 14, HomeAndKitchen, null),
        ("HK-LAMP-001", "LED Desk Lamp", 1499m, 9, HomeAndKitchen, "3 colour modes, USB powered"),
        ("HK-CUP-001", "Ceramic Mug Set of 4", 699m, 33, HomeAndKitchen, null),
        ("HK-TOAS-001", "Pop-up Toaster", 1799m, 3, HomeAndKitchen, "2 slices, 7 browning levels"),
        ("HK-VAC-001", "Robot Vacuum Cleaner", 15999m, 2, HomeAndKitchen, "App control, auto recharge"),

        // Sports
        ("SP-YOGA-001", "Yoga Mat 6mm", 799m, 45, Sports, "Anti-slip, with carry strap"),
        ("SP-DUMB-001", "Dumbbell Set 10kg", 2199m, 10, Sports, "Adjustable plates"),
        ("SP-SHOE-001", "Running Shoes", 3999m, 7, Sports, "Lightweight mesh"),
        ("SP-BAT-001", "English Willow Cricket Bat", 4499m, 4, Sports, "Full size"),
        ("SP-BALL-001", "Football Size 5", 899m, 28, Sports, null),
        ("SP-RACK-001", "Badminton Racket", 1299m, 0, Sports, "Carbon fibre frame"),
        ("SP-BAND-001", "Resistance Bands Set", 599m, 36, Sports, "5 resistance levels"),
        ("SP-SHAK-001", "Shaker Bottle", 349m, 52, Sports, "700 ml, leak-proof"),
        ("SP-HELM-001", "Cycling Helmet", 1799m, 6, Sports, "Adjustable fit, ventilated"),
        ("SP-ROPE-001", "Skipping Rope", 299m, 64, Sports, null),

        // Stationery
        ("ST-PEN-001", "Gel Pen Pack of 10", 199m, 120, Stationery, "Assorted colours"),
        ("ST-NOTE-001", "A5 Dotted Notebook", 299m, 80, Stationery, "160 pages"),
        ("ST-PLAN-001", "2027 Daily Planner", 499m, 5, Stationery, "One page per day"),
        ("ST-HIGH-001", "Highlighter Set of 6", 249m, 44, Stationery, null),
        ("ST-STKY-001", "Sticky Notes Pack", 149m, 0, Stationery, "6 pads, 100 sheets each"),
        ("ST-FNT-001", "Fountain Pen", 899m, 3, Stationery, "Medium nib"),
        ("ST-CALC-001", "Scientific Calculator", 1099m, 13, Stationery, "417 functions"),
        ("ST-DESK-001", "Desk Organizer", 699m, 17, Stationery, null),
        ("ST-WB-001", "Mini Whiteboard", 549m, 21, Stationery, "With marker and eraser"),
        ("ST-SKCH-001", "Sketchbook A4", 399m, 9, Stationery, "Acid-free paper")
    ];

    /// <summary>
    /// Adds the demo categories and products if the catalog is empty.
    /// </summary>
    /// <param name="db">The Catalog DbContext (from a DI scope).</param>
    /// <param name="timeProvider">Clock used for CreatedAt/UpdatedAt. Must return UTC (PostgreSQL timestamptz).</param>
    /// <param name="cancellationToken">Cancels the database calls.</param>
    /// <returns>The number of products added (0 if the catalog already had data).</returns>
    public static async Task<int> SeedAsync(CatalogDbContext db, TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(timeProvider);

        // Already seeded (or real data exists): never touch it.
        if (await db.Categories.AnyAsync(cancellationToken))
        {
            return 0;
        }

        var now = timeProvider.GetUtcNow();

        // Create categories first and remember them by name, so products can point to them.
        var categoriesByName = CategoryNames.ToDictionary(name => name, name => new Category(name, now));
        db.Categories.AddRange(categoriesByName.Values);

        foreach (var (sku, name, price, stock, categoryName, description) in SeedProducts)
        {
            var product = new Product(sku, name, price, stock, categoriesByName[categoryName].Id, now, description);
            db.Products.Add(product);
        }

        // One SaveChanges = one transaction: either all 55 rows are inserted or none are.
        await db.SaveChangesAsync(cancellationToken);
        return SeedProducts.Length;
    }
}
