using Microsoft.EntityFrameworkCore;

namespace ShopLite.Api.Catalog.Data;

/// <summary>
/// Gives the demo products a photo. The files are in the UI project: <c>frontend/shop-web/public/images/products</c>.
/// </summary>
/// <remarks>
/// Separate from the two product seeders, because those skip a database that already has products.
/// This one only touches demo products without an image, so it also updates existing databases, and running it
/// again changes nothing. A product without a photo here shows its category's icon in the UI.
/// </remarks>
public static class ProductImageSeeder
{
    private const string Folder = "/images/products/";

    /// <summary>Hand-written demo products: SKU → photo.</summary>
    private static readonly Dictionary<string, string> PhotosBySku = new()
    {
        ["EL-MOUSE-001"] = "mouse.webp",
        ["EL-KB-001"] = "keyboard.webp",
        ["EL-HEAD-001"] = "headphones.webp",
        ["EL-USB-001"] = "usb-hub.webp",
        ["EL-SSD-001"] = "ssd.webp",
        ["EL-CAM-001"] = "webcam.webp",
        ["EL-SPK-001"] = "speaker.webp",
        ["EL-MON-001"] = "monitor.webp",
        ["EL-CHG-001"] = "charger.webp",

        ["BK-CLEAN-001"] = "open-book.webp",
        ["BK-DDD-001"] = "book-stack.webp",
        ["BK-PRAG-001"] = "open-book.webp",
        ["BK-DDIA-001"] = "book-stack.webp",
        ["BK-REF-001"] = "open-book.webp",
        ["BK-CSHARP-001"] = "book-stack.webp",
        ["BK-EFC-001"] = "open-book.webp",
        ["BK-PHX-001"] = "book-stack.webp",
        ["BK-ATOM-001"] = "open-book.webp",
        ["BK-DEEP-001"] = "book-stack.webp",

        ["HK-KETL-001"] = "kettle.webp",
        ["HK-PAN-001"] = "frying-pan.webp",
        ["HK-MIX-001"] = "mixer.webp",
        ["HK-BTL-001"] = "water-bottle.webp",
        ["HK-AIR-001"] = "air-fryer.webp",
        ["HK-KNF-001"] = "knife.webp",
        ["HK-LAMP-001"] = "desk-lamp.webp",
        ["HK-CUP-001"] = "mug.webp",
        ["HK-TOAS-001"] = "toaster.webp",
        ["HK-VAC-001"] = "robot-vacuum.webp",

        ["SP-YOGA-001"] = "yoga-mat.webp",
        ["SP-DUMB-001"] = "dumbbell.webp",
        ["SP-SHOE-001"] = "running-shoes.webp",
        ["SP-BAT-001"] = "cricket-bat.webp",
        ["SP-BALL-001"] = "football.webp",
        ["SP-RACK-001"] = "racket.webp",
        ["SP-SHAK-001"] = "shaker.webp",
        ["SP-HELM-001"] = "helmet.webp",
        ["SP-ROPE-001"] = "skipping-rope.webp",

        ["ST-PEN-001"] = "gel-pen.webp",
        ["ST-NOTE-001"] = "notebook.webp",
        ["ST-PLAN-001"] = "planner.webp",
        ["ST-HIGH-001"] = "highlighter.webp",
        ["ST-STKY-001"] = "sticky-notes.webp",
        ["ST-FNT-001"] = "fountain-pen.webp",
        ["ST-CALC-001"] = "calculator.webp",
        ["ST-DESK-001"] = "desk-organizer.webp",
        ["ST-WB-001"] = "whiteboard.webp",
        ["ST-SKCH-001"] = "sketchbook.webp",
    };

    /// <summary>Generated products: item name → photo. "Premium Gel Pen 123" is a "Gel Pen".</summary>
    private static readonly Dictionary<string, string> PhotosByItem = new()
    {
        ["Mouse"] = "mouse.webp",
        ["Keyboard"] = "keyboard.webp",
        ["Headphones"] = "headphones.webp",
        ["Charger"] = "charger.webp",
        ["Speaker"] = "speaker.webp",
        ["Webcam"] = "webcam.webp",
        ["Cookbook"] = "cookbook.webp",
        ["Travel Guide"] = "travel-guide.webp",
        ["Science Reader"] = "open-book.webp",
        ["History Atlas"] = "history-atlas.webp",
        ["Puzzle Book"] = "puzzle-book.webp",
        ["Kettle"] = "kettle.webp",
        ["Frying Pan"] = "frying-pan.webp",
        ["Desk Lamp"] = "desk-lamp.webp",
        ["Storage Box"] = "storage-box.webp",
        ["Water Bottle"] = "water-bottle.webp",
        ["Yoga Mat"] = "yoga-mat.webp",
        ["Football"] = "football.webp",
        ["Racket"] = "racket.webp",
        ["Gym Bag"] = "gym-bag.webp",
        ["Notebook"] = "notebook.webp",
        ["Gel Pen"] = "gel-pen.webp",
        ["Planner"] = "planner.webp",
        ["Marker Set"] = "marker-set.webp",
        ["Desk Organizer"] = "desk-organizer.webp",
    };

    /// <summary>Sets the image of every demo product that has none yet.</summary>
    /// <param name="db">The Catalog DbContext (from a DI scope).</param>
    /// <param name="now">Used as the products' new UpdatedAt.</param>
    /// <param name="cancellationToken">Cancels the database calls.</param>
    /// <returns>The number of products that got an image.</returns>
    public static async Task<int> SeedAsync(CatalogDbContext db, DateTimeOffset now, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);

        var products = await db.Products
            .Where(p => p.ImageUrl == null)
            .ToListAsync(cancellationToken);

        var updatedCount = 0;
        foreach (var product in products)
        {
            if (FindPhoto(product.Sku, product.Name) is { } photo)
            {
                product.UpdateDetails(product.Name, product.Description, product.Price, Folder + photo, product.CategoryId, now);
                updatedCount++;
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return updatedCount;
    }

    /// <summary>The photo's file name, or null for products that are not demo data or have no photo.</summary>
    private static string? FindPhoto(string sku, string name)
    {
        if (!sku.StartsWith(CatalogBulkSeeder.SkuPrefix, StringComparison.Ordinal))
        {
            return PhotosBySku.GetValueOrDefault(sku);
        }

        // Drop the first word (style) and the last (number).
        var item = string.Join(' ', name.Split(' ')[1..^1]);
        return PhotosByItem.GetValueOrDefault(item);
    }
}
