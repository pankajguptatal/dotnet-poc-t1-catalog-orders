using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using ShopLite.Api.Common;
using ShopLite.Api.Orders.Contracts;
using ShopLite.Api.Orders.Services;

namespace ShopLite.Api.Orders.Endpoints.ListMyOrders;

/// <summary><c>GET /api/orders</c>: the current shopper's orders, newest first, paged (US-09).</summary>
/// <remarks>"My" comes from the current user on the server, never from a query parameter.</remarks>
public sealed class ListMyOrdersEndpoint(OrderService orderService)
    : Endpoint<ListMyOrdersRequest, Ok<PagedResult<OrderSummaryDto>>>
{
    /// <summary>Route, access and Swagger text.</summary>
    public override void Configure()
    {
        Get("/orders");
        AllowAnonymous();
        Description(b => b.WithName("GetMyOrders").WithTags("Orders"));   // name and group in Swagger and the generated UI client
        Summary(s => s.Summary = "List my orders (newest first)");
    }

    /// <summary>Returns one page; an empty page is still 200.</summary>
    public override async Task<Ok<PagedResult<OrderSummaryDto>>> ExecuteAsync(ListMyOrdersRequest req, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(req);

        var page = req.Page ?? 1;
        var pageSize = req.PageSize ?? ListMyOrdersRequest.DefaultPageSize;

        return TypedResults.Ok(await orderService.ListMyOrdersAsync(page, pageSize, ct));
    }
}
