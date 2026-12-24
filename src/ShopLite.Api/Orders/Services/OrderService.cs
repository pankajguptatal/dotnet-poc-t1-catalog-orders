using Microsoft.EntityFrameworkCore;
using ShopLite.Api.Catalog.Contracts.Stock;
using ShopLite.Api.Common;
using ShopLite.Api.Orders.Contracts;
using ShopLite.Api.Orders.Data;
using ShopLite.Api.Orders.Domain;

namespace ShopLite.Api.Orders.Services;

/// <summary>
/// The Orders use cases: place an order, list and read my orders, cancel my order (US-08, US-09, US-10).
/// </summary>
/// <remarks>
/// <para>Endpoints stay thin and call this class. It coordinates Catalog (stock, prices) and the
/// Orders database, and returns result objects for expected outcomes (no stock, not found...).</para>
/// <para>Every read and change is limited to the <b>current user's</b> orders.</para>
/// </remarks>
public sealed class OrderService(
    OrdersDbContext db,
    ICatalogClient catalogClient,
    ICurrentUser currentUser,
    IOrderNumberGenerator orderNumberGenerator,
    TimeProvider timeProvider)
{
    /// <summary>
    /// Places an order for the current user: reserve stock in Catalog, then save the order.
    /// </summary>
    /// <param name="lines">Product ids and quantities. The client never sends prices.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns><see cref="PlaceOrderResult"/>: Placed, ProductsNotFound or InsufficientStock.</returns>
    /// <remarks>
    /// <para>Steps: merge duplicate lines → reserve stock (all-or-nothing, returns current prices) →
    /// build the order from the <b>reservation</b> → save.</para>
    /// <para><b>Compensation:</b> stock and the order are saved in two separate transactions (two
    /// databases from Week 3). If saving the order fails, the reserved stock is released again.
    /// Known gap: a crash between the two steps leaks the reservation (ADR-004; fix = outbox/saga).</para>
    /// </remarks>
    public async Task<PlaceOrderResult> PlaceOrderAsync(IReadOnlyCollection<StockLine> lines, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(lines);

        // {keyboard,1} + {keyboard,1} → {keyboard,2}: an order has one line per product.
        var merged = lines
            .GroupBy(line => line.ProductId)
            .Select(group => new StockLine(group.Key, group.Sum(line => line.Quantity)))
            .ToList();

        // 1. Ask Catalog to reserve everything. Catalog also tells us the CURRENT name and price.
        var reservation = await catalogClient.ReserveStockAsync(merged, cancellationToken);

        switch (reservation.Status)
        {
            case StockReservationStatus.ProductsNotFound:
                return PlaceOrderResult.NotFound(reservation.MissingProductIds);
            case StockReservationStatus.InsufficientStock:
                return PlaceOrderResult.Insufficient(reservation.Shortages);
        }

        // 2. Build the order from the reservation (snapshot of name + price at purchase time).
        var items = reservation.Items
            .Select(item => new OrderItem(item.ProductId, item.Sku, item.Name, item.UnitPrice, item.Quantity));

        var order = new Order(orderNumberGenerator.Generate(), currentUser.Id, items, timeProvider.GetUtcNow());
        db.Orders.Add(order);

        // 3. Save. If it fails, give the stock back (compensation), then let the error surface as a 500.
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // CancellationToken.None: the release must happen even if the request was cancelled.
            await catalogClient.ReleaseStockAsync(merged, CancellationToken.None);
            throw;
        }

        return PlaceOrderResult.Placed(OrderDto.FromEntity(order));
    }

    /// <summary>
    /// One page of the current user's orders, newest first (US-09).
    /// </summary>
    /// <param name="page">1-based page number.</param>
    /// <param name="pageSize">Orders per page.</param>
    /// <param name="cancellationToken">Cancels the queries.</param>
    public async Task<PagedResult<OrderSummaryDto>> ListMyOrdersAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        var myOrders = db.Orders
            .AsNoTracking()
            .Where(o => o.CustomerId == currentUser.Id);

        var totalCount = await myOrders.CountAsync(cancellationToken);

        var items = await myOrders
            .OrderByDescending(o => o.CreatedAt)
            .ThenBy(o => o.Id)                       // stable order for paging
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new OrderSummaryDto(o.Id, o.OrderNumber, o.Status, o.Items.Count, o.TotalAmount, o.CreatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<OrderSummaryDto>(items, page, pageSize, totalCount);
    }

    /// <summary>
    /// One of the current user's orders, with its lines (US-09).
    /// </summary>
    /// <returns>The order, or <c>null</c> if it doesn't exist <b>or belongs to someone else</b> (→ 404, never 403).</returns>
    public async Task<OrderDto?> GetMyOrderAsync(Guid orderId, CancellationToken cancellationToken)
    {
        return await db.Orders
            .AsNoTracking()
            .Where(o => o.Id == orderId && o.CustomerId == currentUser.Id)
            .Select(o => new OrderDto(
                o.Id,
                o.OrderNumber,
                o.Status,
                o.Items
                    .Select(i => new OrderItemDto(i.ProductId, i.Sku, i.ProductName, i.UnitPrice, i.Quantity, i.LineTotal))
                    .ToList(),
                o.TotalAmount,
                o.CreatedAt))
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Cancels one of the current user's orders while it is still Pending, and puts the stock back (US-10).
    /// </summary>
    /// <returns><see cref="CancelOrderResult"/>: Cancelled, NotFound or NotCancellable.</returns>
    /// <remarks>
    /// <para><b>Race-safe:</b> two "Cancel" clicks at once must not release stock twice. The status is
    /// changed with one atomic conditional UPDATE (<c>... WHERE status = 'Pending'</c>); only the request
    /// that actually updated the row releases the stock.</para>
    /// <para>The rule "only Pending can be cancelled by a shopper" comes from
    /// <see cref="Order.CanBeCancelledByShopper"/>; the UPDATE's condition enforces the same rule in SQL.</para>
    /// </remarks>
    public async Task<CancelOrderResult> CancelMyOrderAsync(Guid orderId, CancellationToken cancellationToken)
    {
        // Read first: distinguishes 404 (not mine / doesn't exist) from 409 (too late), and gives us the lines.
        var order = await db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.CustomerId == currentUser.Id, cancellationToken);

        if (order is null)
        {
            return CancelOrderResult.NotFound();
        }

        if (!order.CanBeCancelledByShopper)
        {
            return CancelOrderResult.NotCancellable(order.Status);
        }

        var now = timeProvider.GetUtcNow();

        // Atomic check-and-change: 1 row = we cancelled it; 0 rows = someone else changed it a moment ago.
        var updatedRows = await db.Orders
            .Where(o => o.Id == orderId && o.CustomerId == currentUser.Id && o.Status == OrderStatus.Pending)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(o => o.Status, OrderStatus.Cancelled)
                    .SetProperty(o => o.UpdatedAt, now),
                cancellationToken);

        if (updatedRows == 0)
        {
            var currentStatus = await db.Orders
                .Where(o => o.Id == orderId)
                .Select(o => o.Status)
                .FirstAsync(cancellationToken);

            return CancelOrderResult.NotCancellable(currentStatus);
        }

        // Only the winning request gets here, so stock is released exactly once.
        var lines = order.Items.Select(i => new StockLine(i.ProductId, i.Quantity)).ToList();
        await catalogClient.ReleaseStockAsync(lines, CancellationToken.None);

        // The entity we read is untracked and still says Pending; apply the same change in memory for the response.
        order.Cancel(now);
        return CancelOrderResult.Cancelled(OrderDto.FromEntity(order));
    }
}
