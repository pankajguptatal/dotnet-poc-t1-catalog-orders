using Microsoft.EntityFrameworkCore;
using NSubstitute;
using ShopLite.Api.Catalog.Contracts.Stock;
using ShopLite.Api.Common;
using ShopLite.Api.Orders.Data;
using ShopLite.Api.Orders.Services;

namespace ShopLite.UnitTests.Orders;

/// <summary>
/// Unit tests for <see cref="OrderService.PlaceOrderAsync"/> and listing.
/// </summary>
/// <remarks>
/// <para>Test doubles: NSubstitute fakes for Catalog, the current user, order numbers and the clock;
/// EF Core InMemory for the Orders database (fast, no PostgreSQL).</para>
/// <para>Not covered here (InMemory has no SQL, constraints, transactions or ExecuteUpdate): the atomic
/// stock UPDATE and cancel. Those get integration tests on real PostgreSQL in Week 3.</para>
/// <para>Pattern in every test: Arrange (set up fakes) → Act (call once) → Assert (check the outcome).</para>
/// </remarks>
[TestClass]
public sealed class OrderServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 24, 6, 0, 0, TimeSpan.Zero);
    private const string ShopperId = "shopper-1";
    private const string OrderNumber = "SL-20261224-TEST01";

    private OrdersDbContext _db = null!;
    private ICatalogClient _catalog = null!;
    private OrderService _service = null!;

    /// <summary>Runs before every test: a fresh in-memory database and fresh fakes, so tests never affect each other.</summary>
    [TestInitialize]
    public void SetUp()
    {
        var options = new DbContextOptionsBuilder<OrdersDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())     // unique name = isolated database per test
            .Options;
        _db = new OrdersDbContext(options);

        _catalog = Substitute.For<ICatalogClient>();

        var currentUser = Substitute.For<ICurrentUser>();
        currentUser.Id.Returns(ShopperId);

        var orderNumbers = Substitute.For<IOrderNumberGenerator>();
        orderNumbers.Generate().Returns(OrderNumber);

        var clock = Substitute.For<TimeProvider>();
        clock.GetUtcNow().Returns(Now);

        _service = new OrderService(_db, _catalog, currentUser, orderNumbers, clock);
    }

    /// <summary>Runs after every test.</summary>
    [TestCleanup]
    public void TearDown() => _db.Dispose();

    [TestMethod]
    public async Task PlaceOrder_WhenStockInsufficient_ReturnsConflict()
    {
        // Arrange: Catalog says "only 0 left"
        var productId = Guid.NewGuid();
        GivenReservationReturns(StockReservationResult.Insufficient([new StockShortage(productId, 2, 0)]));

        // Act
        var result = await _service.PlaceOrderAsync([new StockLine(productId, 2)], CancellationToken.None);

        // Assert: conflict reported, shortage passed through, nothing saved
        Assert.AreEqual(PlaceOrderStatus.InsufficientStock, result.Status);
        Assert.AreEqual(1, result.Shortages.Count);
        Assert.AreEqual(0, result.Shortages[0].Available);
        Assert.AreEqual(0, await _db.Orders.CountAsync());
    }

    [TestMethod]
    public async Task PlaceOrder_UsesCatalogPrices_NotClientPrices()
    {
        // Arrange: the request carries no price at all; Catalog's reservation says ₹3,499
        var productId = Guid.NewGuid();
        GivenReservationReturns(StockReservationResult.Reserved(
            [new ReservedStockItem(productId, "EL-KB-001", "Mechanical Keyboard", 3499m, 2)]));

        // Act
        var result = await _service.PlaceOrderAsync([new StockLine(productId, 2)], CancellationToken.None);

        // Assert: line price and total come from the reservation
        Assert.AreEqual(PlaceOrderStatus.Placed, result.Status);
        Assert.AreEqual(3499m, result.Order!.Items[0].UnitPrice);
        Assert.AreEqual(6998m, result.Order.TotalAmount);
        Assert.AreEqual("Mechanical Keyboard", result.Order.Items[0].ProductName);   // name snapshot too
    }

    [TestMethod]
    public async Task PlaceOrder_WhenProductUnknown_ReturnsProductsNotFound()
    {
        var unknownId = Guid.NewGuid();
        GivenReservationReturns(StockReservationResult.NotFound([unknownId]));

        var result = await _service.PlaceOrderAsync([new StockLine(unknownId, 1)], CancellationToken.None);

        Assert.AreEqual(PlaceOrderStatus.ProductsNotFound, result.Status);
        CollectionAssert.AreEqual(new[] { unknownId }, result.MissingProductIds.ToArray());
        Assert.AreEqual(0, await _db.Orders.CountAsync());
    }

    [TestMethod]
    public async Task PlaceOrder_SavesPendingOrderForCurrentUser()
    {
        var productId = Guid.NewGuid();
        GivenReservationReturns(StockReservationResult.Reserved(
            [new ReservedStockItem(productId, "EL-MOUSE-001", "Wireless Mouse", 799m, 1)]));

        await _service.PlaceOrderAsync([new StockLine(productId, 1)], CancellationToken.None);

        var saved = await _db.Orders.Include(o => o.Items).SingleAsync();
        Assert.AreEqual(ShopperId, saved.CustomerId);
        Assert.AreEqual(OrderNumber, saved.OrderNumber);
        Assert.AreEqual(ShopLite.Api.Orders.Domain.OrderStatus.Pending, saved.Status);
        Assert.AreEqual(Now, saved.CreatedAt);
        Assert.AreEqual(1, saved.Items.Count);
    }

    [TestMethod]
    public async Task PlaceOrder_MergesDuplicateLinesBeforeReserving()
    {
        // Arrange: two lines for the same product
        var productId = Guid.NewGuid();
        GivenReservationReturns(StockReservationResult.Reserved(
            [new ReservedStockItem(productId, "EL-MOUSE-001", "Wireless Mouse", 799m, 3)]));

        // Act
        await _service.PlaceOrderAsync([new StockLine(productId, 1), new StockLine(productId, 2)], CancellationToken.None);

        // Assert: Catalog was asked once, for one merged line of 3
        await _catalog.Received(1).ReserveStockAsync(
            Arg.Is<IReadOnlyCollection<StockLine>>(lines => lines.Count == 1 && lines.First().Quantity == 3),
            Arg.Any<CancellationToken>());
    }

    [TestMethod]
    public async Task ListMyOrders_ReturnsOnlyCurrentUsersOrders()
    {
        // Arrange: one order for me (placed through the service) and one for someone else (added directly)
        var productId = Guid.NewGuid();
        GivenReservationReturns(StockReservationResult.Reserved(
            [new ReservedStockItem(productId, "EL-MOUSE-001", "Wireless Mouse", 799m, 1)]));
        await _service.PlaceOrderAsync([new StockLine(productId, 1)], CancellationToken.None);

        _db.Orders.Add(new ShopLite.Api.Orders.Domain.Order(
            "SL-20261224-OTHER1",
            "someone-else",
            [new ShopLite.Api.Orders.Domain.OrderItem(productId, "EL-MOUSE-001", "Wireless Mouse", 799m, 1)],
            Now));
        await _db.SaveChangesAsync();

        // Act
        var page = await _service.ListMyOrdersAsync(1, 10, CancellationToken.None);

        // Assert
        Assert.AreEqual(1, page.TotalCount);
        Assert.AreEqual(OrderNumber, page.Items[0].OrderNumber);
    }

    /// <summary>Makes the fake Catalog return <paramref name="result"/> for any reservation.</summary>
    private void GivenReservationReturns(StockReservationResult result) =>
        _catalog.ReserveStockAsync(Arg.Any<IReadOnlyCollection<StockLine>>(), Arg.Any<CancellationToken>())
            .Returns(result);
}
