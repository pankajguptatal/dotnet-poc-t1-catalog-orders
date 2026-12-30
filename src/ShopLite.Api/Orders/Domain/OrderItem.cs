namespace ShopLite.Api.Orders.Domain;

/// <summary>
/// One line of an order: which product, how many, and at what price.
/// </summary>
/// <remarks>
/// <para><b>Snapshot:</b> SKU, name and unit price are copied at the moment of purchase. If the product's
/// price changes next week, this order still shows what the shopper actually paid.</para>
/// <para><see cref="ProductId"/> has no database foreign key: products belong to another module
/// (and from Week 3, another database).</para>
/// <para>Part of the <see cref="Order"/> aggregate: created only through an order, never saved on its own.</para>
/// </remarks>
public sealed class OrderItem
{
    /// <summary>Smallest quantity per line.</summary>
    public const int MinQuantity = 1;

    /// <summary>Largest quantity per line (US-08).</summary>
    public const int MaxQuantity = 100;

    /// <summary>Creates a line and calculates its total.</summary>
    /// <param name="productId">The product ordered.</param>
    /// <param name="sku">Product code at purchase time.</param>
    /// <param name="productName">Product name at purchase time.</param>
    /// <param name="unitPrice">Price per unit at purchase time (from Catalog, never from the client).</param>
    /// <param name="quantity">Units, 1 to 100.</param>
    public OrderItem(Guid productId, string sku, string productName, decimal unitPrice, int quantity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sku);
        ArgumentException.ThrowIfNullOrWhiteSpace(productName);

        if (unitPrice <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(unitPrice), unitPrice, "Unit price must be greater than 0.");
        }

        if (quantity is < MinQuantity or > MaxQuantity)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), quantity, $"Quantity must be {MinQuantity}-{MaxQuantity}.");
        }

        Id = Guid.NewGuid();
        ProductId = productId;
        Sku = sku;
        ProductName = productName;
        UnitPrice = unitPrice;
        Quantity = quantity;
        LineTotal = unitPrice * quantity;
    }

    /// <summary>For EF Core materialisation only.</summary>
    private OrderItem()
    {
    }

    /// <summary>Line id.</summary>
    public Guid Id { get; private set; }

    /// <summary>The order this line belongs to (set by EF Core when the order is saved).</summary>
    public Guid OrderId { get; private set; }

    /// <summary>The product ordered (no foreign key; see remarks).</summary>
    public Guid ProductId { get; private set; }

    /// <summary>SKU snapshot.</summary>
    public string Sku { get; private set; } = string.Empty;

    /// <summary>Name snapshot.</summary>
    public string ProductName { get; private set; } = string.Empty;

    /// <summary>Unit price snapshot (INR).</summary>
    public decimal UnitPrice { get; private set; }

    /// <summary>Units ordered.</summary>
    public int Quantity { get; private set; }

    /// <summary><see cref="UnitPrice"/> × <see cref="Quantity"/>, stored so reports don't recalculate it.</summary>
    public decimal LineTotal { get; private set; }
}
