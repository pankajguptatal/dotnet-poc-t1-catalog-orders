using ShopLite.Api.Orders.Domain;

namespace ShopLite.UnitTests.Orders;

/// <summary>
/// Business rules of the <see cref="Order"/> aggregate: totals, line limits and the status state machine.
/// Pure C#: no database, so these run in milliseconds.
/// </summary>
[TestClass]
public sealed class OrderTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void Constructor_CalculatesTotalAndStartsPending()
    {
        var order = CreateOrder(
            new OrderItem(Guid.NewGuid(), "EL-KB-001", "Mechanical Keyboard", 3499m, 2),
            new OrderItem(Guid.NewGuid(), "EL-MOUSE-001", "Wireless Mouse", 799m, 1));

        Assert.AreEqual(7797m, order.TotalAmount);           // 2 × 3499 + 1 × 799
        Assert.AreEqual(OrderStatus.Pending, order.Status);
        Assert.AreEqual(2, order.Items.Count);
    }

    [TestMethod]
    public void Constructor_WhenNoItems_Throws()
    {
        Assert.ThrowsException<ArgumentException>(() => CreateOrder());
    }

    [TestMethod]
    public void Constructor_WhenSameProductTwice_Throws()
    {
        var productId = Guid.NewGuid();

        Assert.ThrowsException<ArgumentException>(() => CreateOrder(
            new OrderItem(productId, "EL-KB-001", "Keyboard", 3499m, 1),
            new OrderItem(productId, "EL-KB-001", "Keyboard", 3499m, 1)));
    }

    [TestMethod]
    [DataRow(OrderStatus.Pending, OrderStatus.Confirmed)]
    [DataRow(OrderStatus.Confirmed, OrderStatus.Shipped)]
    [DataRow(OrderStatus.Shipped, OrderStatus.Delivered)]
    [DataRow(OrderStatus.Pending, OrderStatus.Cancelled)]
    [DataRow(OrderStatus.Confirmed, OrderStatus.Cancelled)]
    public void CanTransition_AllowedMoves_ReturnsTrue(OrderStatus from, OrderStatus to)
    {
        Assert.IsTrue(Order.CanTransition(from, to));
    }

    [TestMethod]
    [DataRow(OrderStatus.Pending, OrderStatus.Shipped)]        // can't skip Confirmed
    [DataRow(OrderStatus.Shipped, OrderStatus.Cancelled)]      // too late to cancel
    [DataRow(OrderStatus.Delivered, OrderStatus.Pending)]      // final
    [DataRow(OrderStatus.Cancelled, OrderStatus.Confirmed)]    // final
    public void CanTransition_ForbiddenMoves_ReturnsFalse(OrderStatus from, OrderStatus to)
    {
        Assert.IsFalse(Order.CanTransition(from, to));
    }

    [TestMethod]
    public void Cancel_WhenPending_SetsCancelledAndUpdatedAt()
    {
        var order = CreateOrder(new OrderItem(Guid.NewGuid(), "EL-KB-001", "Keyboard", 3499m, 1));
        var later = Now.AddMinutes(5);

        order.Cancel(later);

        Assert.AreEqual(OrderStatus.Cancelled, order.Status);
        Assert.AreEqual(later, order.UpdatedAt);
        Assert.IsFalse(order.CanBeCancelledByShopper);
    }

    [TestMethod]
    public void Cancel_WhenShipped_Throws()
    {
        var order = CreateOrder(new OrderItem(Guid.NewGuid(), "EL-KB-001", "Keyboard", 3499m, 1));
        order.ChangeStatus(OrderStatus.Confirmed, Now);
        order.ChangeStatus(OrderStatus.Shipped, Now);

        Assert.ThrowsException<InvalidOperationException>(() => order.Cancel(Now));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(101)]
    public void OrderItem_WhenQuantityOutOfRange_Throws(int quantity)
    {
        Assert.ThrowsException<ArgumentOutOfRangeException>(
            () => new OrderItem(Guid.NewGuid(), "EL-KB-001", "Keyboard", 3499m, quantity));
    }

    /// <summary>Creates a Pending order for the demo shopper with the given lines.</summary>
    private static Order CreateOrder(params OrderItem[] items) =>
        new("SL-20261223-TEST01", "demo-shopper", items, Now);
}
