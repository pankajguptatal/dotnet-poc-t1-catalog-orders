using Microsoft.EntityFrameworkCore;
using ShopLite.Api.Orders.Domain;

namespace ShopLite.Api.Orders.Data;

/// <summary>
/// EF Core session for the Orders module: orders and their lines, in the <c>orders</c> schema.
/// </summary>
/// <remarks>
/// Separate from <c>CatalogDbContext</c> on purpose (ADR-001): its own schema, its own migrations,
/// its own history table. Orders never reads catalog tables; it asks Catalog through <c>ICatalogClient</c>.
/// In Week 3 this context moves to the Orders service with its own database.
/// </remarks>
public sealed class OrdersDbContext(DbContextOptions<OrdersDbContext> options) : DbContext(options)
{
    /// <summary>PostgreSQL schema that holds every Orders table.</summary>
    public const string Schema = "orders";

    /// <summary>Orders (each with its items).</summary>
    public DbSet<Order> Orders => Set<Order>();

    /// <summary>Builds the Orders model from the configuration classes in <c>Orders/Data/Configurations</c> only.</summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(OrdersDbContext).Assembly,
            type => type.Namespace == typeof(OrdersDbContext).Namespace + ".Configurations");
    }
}
