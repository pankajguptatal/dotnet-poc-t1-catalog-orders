using Microsoft.EntityFrameworkCore;
using ShopLite.Api.Catalog.Data;
using ShopLite.Api.Catalog.Domain;

namespace ShopLite.UnitTests.Catalog;

[TestClass]
public sealed class ProductImageSeederTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 29, 10, 0, 0, TimeSpan.Zero);

    private CatalogDbContext _db = null!;

    [TestInitialize]
    public async Task InitializeAsync()
    {
        var options = new DbContextOptionsBuilder<CatalogDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new CatalogDbContext(options);

        await CatalogSeeder.SeedAsync(_db, TimeProvider.System, CancellationToken.None);
        await CatalogBulkSeeder.SeedAsync(_db, 200, Now, CancellationToken.None);
    }

    [TestCleanup]
    public void Cleanup() => _db.Dispose();

    [TestMethod]
    public async Task SeedAsync_OnlyUsesPhotosThatExist()
    {
        await ProductImageSeeder.SeedAsync(_db, Now, CancellationToken.None);

        var photos = await _db.Products
            .Where(p => p.ImageUrl != null)
            .Select(p => p.ImageUrl!)
            .Distinct()
            .ToListAsync();

        Assert.AreNotEqual(0, photos.Count);
        foreach (var photo in photos)
        {
            Assert.IsTrue(File.Exists(FindPublicFolder() + photo), $"{photo} is missing");
        }
    }

    [TestMethod]
    public async Task SeedAsync_WhenRunAgain_ChangesNothing()
    {
        Assert.AreNotEqual(0, await ProductImageSeeder.SeedAsync(_db, Now, CancellationToken.None));
        Assert.AreEqual(0, await ProductImageSeeder.SeedAsync(_db, Now, CancellationToken.None));
    }

    [TestMethod]
    public async Task SeedAsync_LeavesOtherProductsAlone()
    {
        var categoryId = await _db.Categories.Select(c => c.Id).FirstAsync();
        _db.Products.Add(new Product("MY-MOUSE-1", "My Mouse", 10m, 1, categoryId, Now));
        _db.Products.Add(new Product("GEN-999999", "Pro Mouse 999999", 10m, 1, categoryId, Now, imageUrl: "https://example.com/own.jpg"));
        await _db.SaveChangesAsync();

        await ProductImageSeeder.SeedAsync(_db, Now, CancellationToken.None);

        var mine = await _db.Products.SingleAsync(p => p.Sku == "MY-MOUSE-1");
        var withOwnImage = await _db.Products.SingleAsync(p => p.Sku == "GEN-999999");
        Assert.IsNull(mine.ImageUrl);
        Assert.AreEqual("https://example.com/own.jpg", withOwnImage.ImageUrl);
    }

    /// <summary>Walks up from the test's output folder to the repository.</summary>
    private static string FindPublicFolder()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "ShopLite.slnx")))
        {
            folder = folder.Parent;
        }

        Assert.IsNotNull(folder, "Repository folder not found");
        return Path.Combine(folder.FullName, "frontend", "shop-web", "public");
    }
}
