using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopLite.Api.Orders.Domain;

namespace ShopLite.Api.Orders.Data.Configurations;

/// <summary>
/// Maps <see cref="Order"/> to <c>orders.orders</c>, and its items relationship.
/// </summary>
public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    /// <summary>Called by EF Core while building the model (from OrdersDbContext.OnModelCreating).</summary>
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("orders", table =>
            table.HasCheckConstraint("ck_orders_total_non_negative", "total_amount >= 0"));

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();

        builder.Property(o => o.OrderNumber)
            .HasMaxLength(Order.OrderNumberMaxLength)
            .IsRequired();
        builder.HasIndex(o => o.OrderNumber)
            .IsUnique()
            .HasDatabaseName("ix_orders_order_number");

        builder.Property(o => o.CustomerId)
            .HasMaxLength(Order.CustomerIdMaxLength)
            .IsRequired();

        // Stored as text ("Pending"), not a number: readable in SQL, and reordering the enum
        // can never silently change the meaning of existing orders.
        builder.Property(o => o.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(o => o.TotalAmount).HasPrecision(12, 2);
        builder.Property(o => o.CreatedAt).IsRequired();
        builder.Property(o => o.UpdatedAt).IsRequired();

        builder.Ignore(o => o.CanBeCancelledByShopper);   // calculated in C#

        // "My orders, newest first" (US-09): customer_id ascending, created_at DEScending.
        builder.HasIndex(o => new { o.CustomerId, o.CreatedAt })
            .IsDescending(false, true)
            .HasDatabaseName("ix_orders_customer_id_created_at");

        // One order has many items. Items can't exist without their order, so deleting an order
        // deletes its items (Cascade is right here, unlike Category → Products).
        builder.HasMany(o => o.Items)
            .WithOne()
            .HasForeignKey(item => item.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        // Items is a read-only property over the private "_items" list: tell EF to use the field.
        builder.Navigation(o => o.Items)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
