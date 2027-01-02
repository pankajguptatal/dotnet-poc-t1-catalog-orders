using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using ShopLite.Api.Orders.Contracts;
using ShopLite.Api.Orders.Services;

namespace ShopLite.Api.Orders.Endpoints.GetOrder;

/// <summary><c>GET /api/orders/{id}</c>: one of my orders with its lines (US-09).</summary>
/// <remarks>Someone else's order returns 404, not 403, so order ids can't be probed.</remarks>
public sealed class GetOrderEndpoint(OrderService orderService)
    : Endpoint<GetOrderRequest, Results<Ok<OrderDto>, NotFound>>
{
    /// <summary>Route, access and Swagger text.</summary>
    public override void Configure()
    {
        Get("/orders/{id:guid}");
        AllowAnonymous();
        Description(b => b.WithName("GetOrderById").WithTags("Orders"));   // name and group in Swagger and the generated UI client
        Summary(s => s.Summary = "Get one of my orders");
    }

    /// <summary>200 with the order, or 404.</summary>
    public override async Task<Results<Ok<OrderDto>, NotFound>> ExecuteAsync(GetOrderRequest req, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(req);

        var order = await orderService.GetMyOrderAsync(req.Id, ct);
        return order is null ? TypedResults.NotFound() : TypedResults.Ok(order);
    }
}
