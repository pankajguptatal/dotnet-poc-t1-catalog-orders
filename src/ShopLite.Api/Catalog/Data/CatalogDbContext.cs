using Microsoft.EntityFrameworkCore;
using ShopLite.Api.Catalog.Domain;

namespace ShopLite.Api.Catalog.Data;

/// <summary>
/// EF Core session for the Catalog module: products and categories.
/// </summary>
/// <remarks>
/// <para>
/// Think of it as a shopping trolley: queries read from the database, changes collect in the
/// trolley, and nothing is written until <see cref="DbContext.SaveChangesAsync(CancellationToken)"/>
/// "checks out" everything in one transaction.
/// </para>
/// <para>
/// Lifetime is <b>scoped</b> (one instance per HTTP request) because a DbContext is not thread-safe
/// and tracks the entities loaded during that request.
/// </para>
/// <para>
/// All Catalog tables live in the <c>catalog</c> schema. In Week 3 this module moves to its own
/// service and database, so it must never reference the Orders module's tables (ADR-001).
/// </para>
/// </remarks>
public sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options) : DbContext(options)
{
    /// <summary>PostgreSQL schema that holds every Catalog table.</summary>
    public const string Schema = "catalog";

    /// <summary>Products table. A global query filter hides inactive (soft-deleted) products.</summary>
    public DbSet<Product> Products => Set<Product>();

    /// <summary>Categories table.</summary>
    public DbSet<Category> Categories => Set<Category>();

    /// <summary>
    /// Builds EF Core's model: which classes map to which tables, columns, keys and indexes.
    /// Runs once per application start; the result is cached.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.HasDefaultSchema(Schema);

        // citext = case-insensitive text. Used for category names so "Books" and "books" count as duplicates.
        modelBuilder.HasPostgresExtension("citext");

        // pg_trgm = trigram matching. Lets a GIN index speed up ILIKE '%term%' product search (T1.17).
        modelBuilder.HasPostgresExtension("pg_trgm");

        // Apply only the configuration classes in Catalog/Data/Configurations.
        // The Orders module (Thursday) lives in the same assembly; its configurations must not leak in here.
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(CatalogDbContext).Assembly,
            type => type.Namespace == typeof(CatalogDbContext).Namespace + ".Configurations");
    }
}
