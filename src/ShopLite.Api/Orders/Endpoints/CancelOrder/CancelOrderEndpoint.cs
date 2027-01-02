using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using ShopLite.Api.Orders.Contracts;
using ShopLite.Api.Orders.Services;

namespace ShopLite.Api.Orders.Endpoints.CancelOrder;

/// <summary>
/// <c>POST /api/orders/{id}/cancel</c>: cancel my order while it is Pending; stock is put back (US-10).
/// </summary>
/// <remarks>
/// <para>POST to an action sub-resource (not DELETE): cancelling is a business action with rules,
/// and the order is kept (with status Cancelled), not removed.</para>
/// <para><b>Why <c>EndpointWithoutRequest</c>:</b> the only input is the id in the URL. With a request DTO,
/// FastEndpoints expects a JSON body on POST and answers <c>415 Unsupported Media Type</c> when the client
/// sends none (curl, Swagger, a plain button click). Without a request DTO, no body is read; the id is
/// taken from the route with <c>Route&lt;Guid&gt;("id")</c>.</para>
/// </remarks>
public sealed class CancelOrderEndpoint(OrderService orderService)
    : EndpointWithoutRequest<Results<Ok<OrderDto>, NotFound, ProblemHttpResult>>
{
    /// <summary>Route, access and Swagger text.</summary>
    public override void Configure()
    {
        Post("/orders/{id:guid}/cancel");
        AllowAnonymous();
        Description(b => b.WithName("CancelOrder").WithTags("Orders"));   // name and group in Swagger and the generated UI client
        Summary(s =>
        {
            s.Summary = "Cancel one of my orders";
            s.Description = "No request body. Only Pending orders can be cancelled by the shopper; 409 otherwise.";
        });
    }

    /// <summary>200 with the cancelled order, 404 if not mine, 409 if too late.</summary>
    public override async Task<Results<Ok<OrderDto>, NotFound, ProblemHttpResult>> ExecuteAsync(CancellationToken ct)
    {
        // {id:guid} in the route guarantees a valid Guid here (other values don't match the route → 404).
        var orderId = Route<Guid>("id");

        var result = await orderService.CancelMyOrderAsync(orderId, ct);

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
