using ShopLite.Api.Catalog.Domain;

namespace ShopLite.UnitTests.Catalog;

[TestClass]
public sealed class ProductTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid CategoryId = Guid.NewGuid();

    [TestMethod]
    public void Constructor_NormalizesSkuToUpperCase()
    {
        var product = new Product(" kb-mech-001 ", "Mechanical Keyboard", 3499m, 10, CategoryId, Now);

        Assert.AreEqual("KB-MECH-001", product.Sku);
        Assert.IsTrue(product.IsActive);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void Constructor_WhenPriceNotPositive_Throws(int price)
    {
        Assert.ThrowsException<ArgumentOutOfRangeException>(
            () => new Product("KB-1", "Keyboard", price, 10, CategoryId, Now));
    }

    [TestMethod]
    public void Constructor_WhenPriceHasMoreThanTwoDecimals_Throws()
    {
        Assert.ThrowsException<ArgumentException>(
            () => new Product("KB-1", "Keyboard", 10.999m, 10, CategoryId, Now));
    }

    [TestMethod]
    public void Constructor_WhenStockNegative_Throws()
    {
        Assert.ThrowsException<ArgumentOutOfRangeException>(
            () => new Product("KB-1", "Keyboard", 10m, -1, CategoryId, Now));
    }

    [TestMethod]
    [DataRow("ab")]
    [DataRow("has space")]
    [DataRow("UNDER_SCORE")]
    public void NormalizeSku_WhenInvalid_Throws(string sku)
    {
        Assert.ThrowsException<ArgumentException>(() => Product.NormalizeSku(sku));
    }

    [TestMethod]
    [DataRow(0, StockStatus.OutOfStock)]
    [DataRow(1, StockStatus.LowStock)]
    [DataRow(5, StockStatus.LowStock)]
    [DataRow(6, StockStatus.InStock)]
    public void GetStockStatus_ReturnsExpectedStatus(int stock, StockStatus expected)
    {
        Assert.AreEqual(expected, Product.GetStockStatus(stock));
    }

    [TestMethod]
    public void Deactivate_SetsInactiveAndUpdatedAt()
    {
        var product = new Product("KB-1", "Keyboard", 10m, 1, CategoryId, Now);
        var later = Now.AddHours(1);

        product.Deactivate(later);

        Assert.IsFalse(product.IsActive);
        Assert.AreEqual(later, product.UpdatedAt);
    }

    [TestMethod]
    [DataRow("kb-mech-001", true)]     // lower-case is fine: it gets upper-cased
    [DataRow(" EL-1 ", true)]          // surrounding spaces ignored
    [DataRow("ab", false)]             // too short
    [DataRow("has space", false)]
    [DataRow(null, false)]
    public void IsValidSku_MatchesTheConstructorRule(string? sku, bool expected)
    {
        Assert.AreEqual(expected, Product.IsValidSku(sku));
    }
}
