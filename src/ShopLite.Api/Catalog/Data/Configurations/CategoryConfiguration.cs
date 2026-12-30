using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopLite.Api.Catalog.Domain;

namespace ShopLite.Api.Catalog.Data.Configurations;

/// <summary>
/// Maps <see cref="Category"/> to the <c>catalog.categories</c> table.
/// </summary>
/// <remarks>
/// We use the Fluent API (this class) instead of attributes on the entity, so the domain class
/// stays free of database details.
/// </remarks>
public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    /// <summary>Called by EF Core while building the model (from CatalogDbContext.OnModelCreating).</summary>
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("categories");

        builder.HasKey(c => c.Id);

        // The Category constructor creates the Guid itself, so EF must not try to generate one.
        builder.Property(c => c.Id).ValueGeneratedNever();

        // citext column: comparisons and the unique index below ignore upper/lower case.
        builder.Property(c => c.Name)
            .HasColumnType("citext")
            .HasMaxLength(Category.NameMaxLength)
            .IsRequired();

        // Two categories cannot share a name ("Books" vs "books" counts as the same, thanks to citext).
        builder.HasIndex(c => c.Name)
            .IsUnique()
            .HasDatabaseName("ix_categories_name");

        builder.Property(c => c.CreatedAt).IsRequired();
    }
}
