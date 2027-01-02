using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using ShopLite.Api.Catalog.Contracts.Stock;
using ShopLite.Api.Orders.Contracts;
using ShopLite.Api.Orders.Services;

namespace ShopLite.Api.Orders.Endpoints.PlaceOrder;

/// <summary>
/// <c>POST /api/orders</c>: place an order for the current shopper (US-08).
/// </summary>
/// <remarks>
/// FastEndpoints REPR style: this class = route + handler. The request DTO and validator live next to it.
/// The endpoint only translates <see cref="PlaceOrderResult"/> into HTTP; the work is in <see cref="OrderService"/>.
/// </remarks>
public sealed class PlaceOrderEndpoint(OrderService orderService)
    : Endpoint<PlaceOrderRequest, Results<Created<OrderDto>, ProblemHttpResult>>
{
    /// <summary>Route, access and Swagger text. Runs once at startup.</summary>
    public override void Configure()
    {
        Post("/orders");            // + global prefix "api" → POST /api/orders
        AllowAnonymous();           // FastEndpoints is secure by default; Week 3 replaces this with a Shopper policy
        Description(b => b.WithName("PlaceOrder").WithTags("Orders"));   // name and group in Swagger and the generated UI client
        Summary(s =>
        {
            s.Summary = "Place an order";
            s.Description = "Reserves stock and saves the order. 201 on success, 404 for unknown products, 409 if stock is short.";
        });
    }

    /// <summary>Handles one request (already validated by <see cref="PlaceOrderValidator"/>).</summary>
    public override async Task<Results<Created<OrderDto>, ProblemHttpResult>> ExecuteAsync(
        PlaceOrderRequest req,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(req);

        var lines = req.Items.Select(i => new StockLine(i.ProductId, i.Quantity)).ToList();
        var result = await orderService.PlaceOrderAsync(lines, ct);

        return result.Status switch
        {
            PlaceOrderStatus.Placed =>
                TypedResults.Created($"/api/orders/{result.Order!.Id}", result.Order),

            PlaceOrderStatus.ProductsNotFound => TypedResults.Problem(
                title: "Products not found",
                detail: "One or more products don't exist or are no longer sold.",
                statusCode: StatusCodes.Status404NotFound,
                extensions: new Dictionary<string, object?>
                {
                    ["code"] = "products_not_found",
                    ["missingProductIds"] = result.MissingProductIds
                }),

            // InsufficientStock: 409 = the request is valid, but the current stock doesn't allow it.
            _ => TypedResults.Problem(
                title: "Insufficient stock",
                detail: $"Not enough stock for {result.Shortages.Count} product(s).",
                statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?>
                {
                    ["code"] = "insufficient_stock",
                    ["shortages"] = result.Shortages
                })
        };
    }
}
