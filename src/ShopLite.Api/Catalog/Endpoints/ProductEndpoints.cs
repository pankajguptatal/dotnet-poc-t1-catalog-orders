using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using ShopLite.Api.Catalog.Contracts;
using ShopLite.Api.Catalog.Data;
using ShopLite.Api.Catalog.Domain;

namespace ShopLite.Api.Catalog.Endpoints;

/// <summary>
/// Minimal API endpoints under <c>/api/products</c>.
/// </summary>
/// <remarks>
/// Each handler is a small static method: bind the input, run one query or service call,
/// and turn the result into an HTTP response. No business rules live here.
/// Coming next: search/paging (T1.18), create (T1.19), update/delete (T1.20).
/// </remarks>
public static class ProductEndpoints
{
    /// <summary>
    /// Registers the product endpoints on the <c>/api/products</c> route group.
    /// </summary>
    /// <param name="group">The route group created in <see cref="CatalogEndpoints"/>.</param>
    /// <returns>The same group, so calls can be chained.</returns>
    public static RouteGroupBuilder MapProductEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        // {id:guid} is a route constraint: "/api/products/abc" doesn't match this route at all (404),
        // so the handler only ever receives a valid Guid.
        group.MapGet("/{id:guid}", GetProductByIdAsync)
            .WithName("GetProductById")            // stable operationId → good names in the Week 2 generated client
            .WithSummary("Get one product by id")
            .WithDescription("Returns 404 (ProblemDetails) when the product doesn't exist or is inactive.");

        return group;
    }

    /// <summary>
    /// <c>GET /api/products/{id}</c>: full details of one active product (US-03).
    /// </summary>
    /// <param name="id">Product id from the URL.</param>
    /// <param name="db">Catalog DbContext, injected per request.</param>
    /// <param name="cancellationToken">Cancelled if the client disconnects; stops the SQL query too.</param>
    /// <returns>
    /// <c>200 OK</c> with a <see cref="ProductDto"/>, or <c>404 Not Found</c>
    /// (UseStatusCodePages turns the empty 404 into a ProblemDetails body).
    /// </returns>
    /// <remarks>
    /// The return type <c>Results&lt;Ok&lt;ProductDto&gt;, NotFound&gt;</c> lists every possible outcome,
    /// so Swagger documents both responses automatically and the compiler blocks undeclared ones.
    /// </remarks>
    public static async Task<Results<Ok<ProductDto>, NotFound>> GetProductByIdAsync(
        Guid id,
        CatalogDbContext db,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);

        // Projection (Select into a DTO):
        //  - fetches only the columns we return, and JOINs categories for the name (no Include needed);
        //  - results are never tracked, so this is a cheap read-only query;
        //  - the soft-delete query filter still applies, so inactive products return null → 404.
        var product = await db.Products
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new ProductDto(
                p.Id,
                p.Sku,
                p.Name,
                p.Description,
                p.Price,
                p.StockQuantity,
                // A C# method is allowed here because this is the FINAL projection: EF fetches
                // stock_quantity and runs the method in memory. It would NOT work inside Where/OrderBy.
                Product.GetStockStatus(p.StockQuantity),
                new CategoryRefDto(p.Category.Id, p.Category.Name),
                p.ImageUrl))
            .FirstOrDefaultAsync(cancellationToken);

        return product is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(product);
    }
}
