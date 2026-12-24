using ShopLite.Api.Catalog.Contracts.Stock;

namespace ShopLite.Api.Orders.Services;

/// <summary>
/// What the Orders module needs from Catalog: reserve stock (getting current prices back) and release it.
/// </summary>
/// <remarks>
/// <para>Defined by Orders (the consumer), so Orders depends only on this small interface,
/// never on Catalog's database or classes.</para>
/// <para>Implementations: <see cref="InProcessCatalogClient"/> now (a direct method call);
/// <c>HttpCatalogClient</c> in Week 3 (an HTTP call to the Catalog service). Swapping is one DI line.</para>
/// <para>Weeks 1–2 shortcut: reuses Catalog's stock contract records. In Week 3 the Orders service
/// gets its own copies, because separate services don't share code.</para>
/// </remarks>
public interface ICatalogClient
{
    /// <summary>Reserves stock for all lines or none, returning current names and prices.</summary>
    Task<StockReservationResult> ReserveStockAsync(IReadOnlyCollection<StockLine> lines, CancellationToken cancellationToken);

    /// <summary>Returns stock (order cancelled, or saving the order failed after reserving).</summary>
    Task ReleaseStockAsync(IReadOnlyCollection<StockLine> lines, CancellationToken cancellationToken);
}
