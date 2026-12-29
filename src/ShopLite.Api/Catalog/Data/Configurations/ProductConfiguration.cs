using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopLite.Api.Catalog.Domain;

namespace ShopLite.Api.Catalog.Data.Configurations;

/// <summary>
/// Maps <see cref="Product"/> to the <c>catalog.products</c> table: columns, constraints,
/// the relationship to <see cref="Category"/>, indexes and the soft-delete filter.
/// </summary>
public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    /// <summary>Called by EF Core while building the model (from CatalogDbContext.OnModelCreating).</summary>
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("products", table =>
        {
            // Database-level safety net. Even if a bug skips validation, PostgreSQL refuses bad rows.
            table.HasCheckConstraint("ck_products_price_positive", "price > 0");
            table.HasCheckConstraint("ck_products_stock_non_negative", "stock_quantity >= 0");
        });

        builder.HasKey(p => p.Id);

        // The Product constructor creates the Guid itself, so EF must not try to generate one.
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Property(p => p.Sku)
            .HasMaxLength(Product.SkuMaxLength)
            .IsRequired();

        // The only thing that truly prevents duplicate SKUs: two requests can pass validation at the
        // same moment, but the database lets only one insert win (the other gets error 23505 → 409).
        builder.HasIndex(p => p.Sku)
            .IsUnique()
            .HasDatabaseName("ix_products_sku");

        builder.Property(p => p.Name)
            .HasMaxLength(Product.NameMaxLength)
            .IsRequired();

        // Description is "string?" in C#, so EF makes the column nullable automatically (nullable reference types).
        builder.Property(p => p.Description);

        // Money: numeric(10,2). Never float/double for money (rounding errors).
        builder.Property(p => p.Price).HasPrecision(10, 2);

        builder.Property(p => p.StockQuantity).IsRequired();

        builder.Property(p => p.ImageUrl).HasMaxLength(Product.ImageUrlMaxLength);

        builder.Property(p => p.IsActive).IsRequired();
        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.UpdatedAt).IsRequired();

        // StockStatus is calculated in C# from StockQuantity; it is not stored.
        builder.Ignore(p => p.StockStatus);

        // Relationship: many products belong to one category.
        // Restrict = the database refuses to delete a category that still has products
        // (Cascade would silently delete the products too, which old orders still refer to).
        builder.HasOne(p => p.Category)
            .WithMany()
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // Speeds up "filter by category" and the product count per category.
        builder.HasIndex(p => p.CategoryId)
            .HasDatabaseName("ix_products_category_id");

        // Speeds up the default product list (active products sorted by name).
        builder.HasIndex(p => new { p.IsActive, p.Name })
            .HasDatabaseName("ix_products_is_active_name");

        // Trigram (GIN) index: makes "name contains 'mou'" (ILIKE '%mou%') fast on large tables.
        // A normal B-tree index can't help a pattern that starts with %.
        builder.HasIndex(p => p.Name)
            .HasMethod("gin")
            .HasOperators("gin_trgm_ops")
            .HasDatabaseName("ix_products_name_trgm");

        // Search is "name OR sku", and PostgreSQL can only use indexes for an OR if BOTH sides have one.
        // Without this index the whole table is read (128 ms → 8 ms at 100,000 products, Week 1 review).
        // The second argument names the index in the EF model: needed because sku already has a (unique) index.
        builder.HasIndex(p => p.Sku, "ix_products_sku_trgm")
            .HasMethod("gin")
            .HasOperators("gin_trgm_ops")
            .HasDatabaseName("ix_products_sku_trgm");

        // Soft delete: every query on Products silently gets "WHERE is_active = true".
        // Admin screens that need inactive products call IgnoreQueryFilters().
        builder.HasQueryFilter(p => p.IsActive);

        // Coming in Week 3 (moved from T1.20): optimistic concurrency on PostgreSQL's xmin system column.
    }
}
