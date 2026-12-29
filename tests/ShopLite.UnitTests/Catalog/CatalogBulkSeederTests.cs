using Microsoft.EntityFrameworkCore;
using ShopLite.Api.Catalog.Data;
using ShopLite.Api.Catalog.Domain;

namespace ShopLite.UnitTests.Catalog;

[TestClass]
public sealed class CatalogBulkSeederTests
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

        // The bulk seeder needs the categories that CatalogSeeder creates.
        await CatalogSeeder.SeedAsync(_db, TimeProvider.System, CancellationToken.None);
    }

    [TestCleanup]
    public void Cleanup() => _db.Dispose();

    [TestMethod]
    public async Task SeedAsync_WhenRunAgain_AddsOnlyMissingProducts()
    {
        Assert.AreEqual(20, await CatalogBulkSeeder.SeedAsync(_db, 20, Now, CancellationToken.None));
        Assert.AreEqual(0, await CatalogBulkSeeder.SeedAsync(_db, 20, Now, CancellationToken.None));
        Assert.AreEqual(10, await CatalogBulkSeeder.SeedAsync(_db, 30, Now, CancellationToken.None));

        Assert.AreEqual(30, await _db.Products.CountAsync(p => p.Sku.StartsWith("GEN-")));
    }

    [TestMethod]
    public async Task SeedAsync_CreatesEveryStockStatus()
    {
        await CatalogBulkSeeder.SeedAsync(_db, 20, Now, CancellationToken.None);

        var quantities = await _db.Products
            .Where(p => p.Sku.StartsWith("GEN-"))
            .Select(p => p.StockQuantity)
            .ToListAsync();
        var statuses = quantities.Select(Product.GetStockStatus).Distinct().ToList();

        CollectionAssert.AreEquivalent(Enum.GetValues<StockStatus>(), statuses);
    }
}
