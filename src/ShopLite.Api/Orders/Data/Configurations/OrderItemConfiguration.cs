using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopLite.Api.Orders.Domain;

namespace ShopLite.Api.Orders.Data.Configurations;

/// <summary>
/// Maps <see cref="OrderItem"/> to <c>orders.order_items</c>.
/// </summary>
public sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    /// <summary>Called by EF Core while building the model (from OrdersDbContext.OnModelCreating).</summary>
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("order_items", table =>
        {
            table.HasCheckConstraint("ck_order_items_quantity_positive", "quantity > 0");
            table.HasCheckConstraint("ck_order_items_unit_price_positive", "unit_price > 0");
        });

        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();

        // Index on the foreign key to orders (EF would create it anyway; named explicitly for maintainability).
        builder.HasIndex(i => i.OrderId)
            .HasDatabaseName("ix_order_items_order_id");

        // No foreign key to catalog.products: different module (Week 3: different database).
        // The index still helps "which orders contain product X?" questions.
        builder.Property(i => i.ProductId).IsRequired();
        builder.HasIndex(i => i.ProductId)
            .HasDatabaseName("ix_order_items_product_id");

        // Snapshots: same limits as the Catalog's columns.
        builder.Property(i => i.Sku).HasMaxLength(32).IsRequired();
        builder.Property(i => i.ProductName).HasMaxLength(100).IsRequired();

        builder.Property(i => i.UnitPrice).HasPrecision(10, 2);
        builder.Property(i => i.LineTotal).HasPrecision(12, 2);
    }
}
