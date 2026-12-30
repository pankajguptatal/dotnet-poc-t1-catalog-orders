using Microsoft.EntityFrameworkCore;

namespace ShopLite.Api.Orders.Data;

/// <summary>
/// Applies pending Orders migrations when the app starts in Development.
/// No seed data: orders are created by placing them.
/// </summary>
public static class OrdersDatabaseInitializer
{
    /// <summary>Applies migrations for <see cref="OrdersDbContext"/>. Call once in Program.cs after <c>Build()</c>.</summary>
    /// <param name="app">The built web application.</param>
    /// <param name="cancellationToken">Cancels startup work.</param>
    public static async Task InitializeOrdersDatabaseAsync(this WebApplication app, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(app);

        // Scoped service at startup → create a scope by hand (same reason as the Catalog initializer).
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
