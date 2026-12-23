using Microsoft.EntityFrameworkCore;
using ShopLite.Api.Catalog.Contracts.Stock;
using ShopLite.Api.Catalog.Data;

namespace ShopLite.Api.Catalog.Services;

/// <summary>
/// Reserves and releases product stock safely, even when many orders arrive at the same moment.
/// Used by the Orders module through <c>ICatalogClient</c> (in-process now, over HTTP from Week 3).
/// </summary>
/// <remarks>
/// <para><b>The problem it solves (overselling):</b> stock 1, two shoppers order at once. If we
/// "read stock, check in C#, then write", both read 1, both pass, both write 0: two orders, one item.</para>
/// <para><b>The fix:</b> one atomic SQL statement per line that checks and decrements together:
/// <c>UPDATE products SET stock_quantity = stock_quantity - @qty WHERE id = @id AND stock_quantity &gt;= @qty</c>.
/// PostgreSQL locks the row; the second shopper's UPDATE re-checks against the new value and matches 0 rows.</para>
/// <para>All lines run in one transaction: if any line is short, everything is rolled back (all-or-nothing).</para>
/// </remarks>
public sealed class StockService(CatalogDbContext db, TimeProvider timeProvider)
{
    /// <summary>
    /// Reserves stock for every line, or nothing at all.
    /// </summary>
    /// <param name="lines">Products and quantities. Duplicate product ids are merged first.</param>
    /// <param name="cancellationToken">Cancels the database work (the transaction rolls back).</param>
    /// <returns>
    /// <see cref="StockReservationResult.Reserved"/> with current names and prices,
    /// <see cref="StockReservationResult.NotFound"/> if any product is unknown/inactive, or
    /// <see cref="StockReservationResult.Insufficient"/> listing every short line.
    /// </returns>
    public async Task<StockReservationResult> ReserveAsync(IReadOnlyCollection<StockLine> lines, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var requested = MergeDuplicateLines(lines);
        var productIds = requested.Select(line => line.ProductId).ToList();

        // 1. Load current name/price for the requested products (active only, thanks to the query filter).
        var products = await db.Products
            .AsNoTracking()
            .Where(p => productIds.Contains(p.Id))                  // SQL: WHERE id = ANY(@productIds)
            .Select(p => new { p.Id, p.Sku, p.Name, p.Price })
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var missing = productIds.Where(id => !products.ContainsKey(id)).ToList();
        if (missing.Count > 0)
        {
            return StockReservationResult.NotFound(missing);
        }

        var now = timeProvider.GetUtcNow();
        var shortages = new List<StockShortage>();

        // 2. One transaction for all lines: all reserved, or none.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        foreach (var line in requested)
        {
            // Atomic check-and-decrement. ExecuteUpdateAsync sends one UPDATE straight to the database
            // (no entity loading). It returns how many rows matched: 1 = reserved, 0 = not enough stock.
            var updatedRows = await db.Products
                .Where(p => p.Id == line.ProductId && p.StockQuantity >= line.Quantity)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(p => p.StockQuantity, p => p.StockQuantity - line.Quantity)
                        .SetProperty(p => p.UpdatedAt, now),
                    cancellationToken);

            if (updatedRows == 0)
            {
                // Keep going so the shopper learns about EVERY short line in one response.
                var available = await db.Products
                    .Where(p => p.Id == line.ProductId)
                    .Select(p => p.StockQuantity)
                    .FirstAsync(cancellationToken);

                shortages.Add(new StockShortage(line.ProductId, line.Quantity, available));
            }
        }

        if (shortages.Count > 0)
        {
            await transaction.RollbackAsync(cancellationToken);    // undo the lines that did succeed
            return StockReservationResult.Insufficient(shortages);
        }

        await transaction.CommitAsync(cancellationToken);

        var reserved = requested
            .Select(line =>
            {
                var product = products[line.ProductId];
                return new ReservedStockItem(product.Id, product.Sku, product.Name, product.Price, line.Quantity);
            })
            .ToList();

        return StockReservationResult.Reserved(reserved);
    }

    /// <summary>
    /// Puts stock back, e.g. when an order is cancelled (US-10) or saving the order failed after reserving.
    /// </summary>
    /// <param name="lines">Products and quantities to return to stock.</param>
    /// <param name="cancellationToken">Cancels the database work.</param>
    /// <remarks>
    /// Uses <c>IgnoreQueryFilters()</c>: stock is returned even if the product was deactivated in the meantime.
    /// </remarks>
    public async Task ReleaseAsync(IReadOnlyCollection<StockLine> lines, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var now = timeProvider.GetUtcNow();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        foreach (var line in MergeDuplicateLines(lines))
        {
            await db.Products
                .IgnoreQueryFilters()
                .Where(p => p.Id == line.ProductId)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(p => p.StockQuantity, p => p.StockQuantity + line.Quantity)
                        .SetProperty(p => p.UpdatedAt, now),
                    cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>
    /// Turns <c>[{A, 1}, {A, 1}, {B, 2}]</c> into <c>[{A, 2}, {B, 2}]</c>. Without this, each A line
    /// alone could pass a "stock ≥ 1" check even though 2 are needed.
    /// </summary>
    private static List<StockLine> MergeDuplicateLines(IEnumerable<StockLine> lines) =>
        lines
            .GroupBy(line => line.ProductId)
            .Select(group => new StockLine(group.Key, group.Sum(line => line.Quantity)))
            .ToList();
}
