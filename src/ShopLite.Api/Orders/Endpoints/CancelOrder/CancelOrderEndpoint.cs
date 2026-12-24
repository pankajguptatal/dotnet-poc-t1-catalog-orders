using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using ShopLite.Api.Orders.Contracts;
using ShopLite.Api.Orders.Services;

namespace ShopLite.Api.Orders.Endpoints.CancelOrder;

/// <summary>
/// <c>POST /api/orders/{id}/cancel</c>: cancel my order while it is Pending; stock is put back (US-10).
/// </summary>
/// <remarks>
/// POST to an action sub-resource (not DELETE): cancelling is a business action with rules,
/// and the order is kept (with status Cancelled), not removed.
/// </remarks>
public sealed class CancelOrderEndpoint(OrderService orderService)
    : Endpoint<CancelOrderRequest, Results<Ok<OrderDto>, NotFound, ProblemHttpResult>>
{
    /// <summary>Route, access and Swagger text.</summary>
    public override void Configure()
    {
        Post("/orders/{id:guid}/cancel");
        AllowAnonymous();
        Tags("Orders");
        Summary(s =>
        {
            s.Summary = "Cancel one of my orders";
            s.Description = "Only Pending orders can be cancelled by the shopper. 409 otherwise.";
        });
    }

    /// <summary>200 with the cancelled order, 404 if not mine, 409 if too late.</summary>
    public override async Task<Results<Ok<OrderDto>, NotFound, ProblemHttpResult>> ExecuteAsync(
        CancelOrderRequest req,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(req);

        var result = await orderService.CancelMyOrderAsync(req.Id, ct);

        return result.Status switch
        {
            CancelOrderStatus.Cancelled => TypedResults.Ok(result.Order!),
            CancelOrderStatus.NotFound => TypedResults.NotFound(),
            _ => TypedResults.Problem(
                title: "Order can't be cancelled",
                detail: $"Only Pending orders can be cancelled. This order is {result.CurrentStatus}.",
                statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?>
                {
                    ["code"] = "order_not_cancellable",
                    ["currentStatus"] = result.CurrentStatus?.ToString()
                })
        };
    }
}
