using ShopLite.Api.Catalog.Contracts.Stock;
using ShopLite.Api.Catalog.Services;

namespace ShopLite.Api.Orders.Services;

/// <summary>
/// Weeks 1–2 implementation of <see cref="ICatalogClient"/>: Catalog runs in the same process,
/// so "calling Catalog" is a plain method call to <see cref="StockService"/>.
/// </summary>
/// <remarks>Replaced in Week 3 by an HTTP client; <c>OrderService</c> won't notice the difference.</remarks>
public sealed class InProcessCatalogClient(StockService stockService) : ICatalogClient
{
    /// <inheritdoc />
    public Task<StockReservationResult> ReserveStockAsync(IReadOnlyCollection<StockLine> lines, CancellationToken cancellationToken) =>
        stockService.ReserveAsync(lines, cancellationToken);

    /// <inheritdoc />
    public Task ReleaseStockAsync(IReadOnlyCollection<StockLine> lines, CancellationToken cancellationToken) =>
        stockService.ReleaseAsync(lines, cancellationToken);
}
