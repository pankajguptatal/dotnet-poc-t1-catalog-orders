using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ShopLite.Api.Catalog.Options;

namespace ShopLite.Api.Catalog.Data;

/// <summary>
/// Prepares the Catalog database when the app starts in Development:
/// applies pending EF Core migrations, then seeds demo data.
/// </summary>
/// <remarks>
/// Development only, on purpose. In production, migrations are a reviewed, separate deployment step
/// (several app instances starting at once must not race to change the schema).
/// </remarks>
public static class CatalogDatabaseInitializer
{
    /// <summary>
    /// Applies migrations and seeds the catalog. Call once in Program.cs after <c>builder.Build()</c>.
    /// </summary>
    /// <param name="app">The built web application.</param>
    /// <param name="cancellationToken">Cancels startup work.</param>
    public static async Task InitializeCatalogDatabaseAsync(this WebApplication app, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(app);

        // DbContext is a scoped service, and there is no HTTP request at startup,
        // so we create a scope by hand and dispose it when done.
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var timeProvider = scope.ServiceProvider.GetRequiredService<TimeProvider>();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<CatalogOptions>>().Value;

        // Creates the schema/tables if missing, or applies any newer migrations.
        // Same effect as running "dotnet ef database update" by hand.
        await db.Database.MigrateAsync(cancellationToken);

        await CatalogSeeder.SeedAsync(db, timeProvider, cancellationToken);
        await CatalogBulkSeeder.SeedAsync(db, options.GeneratedProductCount, timeProvider.GetUtcNow(), cancellationToken);
        await ProductImageSeeder.SeedAsync(db, timeProvider.GetUtcNow(), cancellationToken);
    }
}
