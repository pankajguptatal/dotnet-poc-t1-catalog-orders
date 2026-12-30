namespace ShopLite.Api.Orders.Domain;

/// <summary>
/// A shopper's order: the root of the Order aggregate (it owns its <see cref="OrderItem"/>s).
/// </summary>
/// <remarks>
/// <para><b>Aggregate:</b> items are added only through the constructor and exposed read-only, so
/// nobody can change an order's lines behind its back and break its total.</para>
/// <para><b>State machine:</b> status changes go through <see cref="ChangeStatus"/> /
/// <see cref="Cancel"/>, which enforce the allowed moves in <see cref="CanTransition"/>.
/// These are plain C# rules with no database, so they're easy to unit test.</para>
/// </remarks>
public sealed class Order
{
    /// <summary>Fewest lines in an order.</summary>
    public const int MinLines = 1;

    /// <summary>Most lines in an order (US-08).</summary>
    public const int MaxLines = 20;

    /// <summary>Maximum length of <see cref="OrderNumber"/>.</summary>
    public const int OrderNumberMaxLength = 20;

    /// <summary>Maximum length of <see cref="CustomerId"/>.</summary>
    public const int CustomerIdMaxLength = 64;

    // The real list is private; outside code sees a read-only view (Items).
    // EF Core fills this field directly (backing field, configured in OrderConfiguration).
    private readonly List<OrderItem> _items = [];

    /// <summary>Creates a new order in <see cref="OrderStatus.Pending"/> status and calculates its total.</summary>
    /// <param name="orderNumber">Human-readable number, e.g. <c>SL-20261224-7F3A9C</c>.</param>
    /// <param name="customerId">Who placed it (Weeks 1–2: "demo-shopper"; Week 3: the JWT subject).</param>
    /// <param name="items">1 to 20 lines, each for a different product.</param>
    /// <param name="createdAt">When it was placed (UTC).</param>
    public Order(string orderNumber, string customerId, IEnumerable<OrderItem> items, DateTimeOffset createdAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(orderNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId);
        ArgumentNullException.ThrowIfNull(items);

        _items.AddRange(items);

        if (_items.Count is < MinLines or > MaxLines)
        {
            throw new ArgumentException($"An order must have {MinLines}-{MaxLines} lines.", nameof(items));
        }

        if (_items.Select(item => item.ProductId).Distinct().Count() != _items.Count)
        {
            throw new ArgumentException("Each product can appear only once in an order; merge the quantities.", nameof(items));
        }

        Id = Guid.NewGuid();
        OrderNumber = orderNumber;
        CustomerId = customerId;
        Status = OrderStatus.Pending;
        TotalAmount = _items.Sum(item => item.LineTotal);
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    /// <summary>For EF Core materialisation only.</summary>
    private Order()
    {
    }

    /// <summary>Order id.</summary>
    public Guid Id { get; private set; }

    /// <summary>Human-readable number shown to the shopper.</summary>
    public string OrderNumber { get; private set; } = string.Empty;

    /// <summary>Owner of the order. "My orders" always filters on this.</summary>
    public string CustomerId { get; private set; } = string.Empty;

    /// <summary>Current status.</summary>
    public OrderStatus Status { get; private set; }

    /// <summary>Sum of all line totals (INR).</summary>
    public decimal TotalAmount { get; private set; }

    /// <summary>When the order was placed (UTC).</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>When the order last changed (UTC).</summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>The order's lines, read-only.</summary>
    public IReadOnlyCollection<OrderItem> Items => _items;

    /// <summary>A shopper may cancel only while the order is still Pending (US-10).</summary>
    public bool CanBeCancelledByShopper => Status == OrderStatus.Pending;

    /// <summary>
    /// The order status rules in one place: is moving from <paramref name="from"/> to <paramref name="to"/> allowed?
    /// </summary>
    public static bool CanTransition(OrderStatus from, OrderStatus to) => (from, to) switch
    {
        (OrderStatus.Pending, OrderStatus.Confirmed) => true,
        (OrderStatus.Confirmed, OrderStatus.Shipped) => true,
        (OrderStatus.Shipped, OrderStatus.Delivered) => true,
        (OrderStatus.Pending or OrderStatus.Confirmed, OrderStatus.Cancelled) => true,
        _ => false
    };

    /// <summary>
    /// Moves the order to <paramref name="newStatus"/>.
    /// Callers should check <see cref="CanTransition"/> first and return 409 to the client;
    /// reaching the exception here means a bug skipped that check.
    /// </summary>
    /// <exception cref="InvalidOperationException">The move is not allowed.</exception>
    public void ChangeStatus(OrderStatus newStatus, DateTimeOffset now)
    {
        if (!CanTransition(Status, newStatus))
        {
            throw new InvalidOperationException($"Cannot change order status from {Status} to {newStatus}.");
        }

        Status = newStatus;
        UpdatedAt = now;
    }

    /// <summary>Cancels the order. The caller must also release the stock (Catalog).</summary>
    /// <exception cref="InvalidOperationException">The order is already Shipped, Delivered or Cancelled.</exception>
    public void Cancel(DateTimeOffset now) => ChangeStatus(OrderStatus.Cancelled, now);
}
