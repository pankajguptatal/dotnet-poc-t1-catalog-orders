using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using ShopLite.Api.Catalog.Contracts;
using ShopLite.Api.Catalog.Data;
using ShopLite.Api.Catalog.Domain;
using ShopLite.Api.Catalog.Options;
using ShopLite.Api.Common;

namespace ShopLite.Api.Catalog.Endpoints;

/// <summary>
/// Minimal API endpoints under <c>/api/products</c>.
/// </summary>
/// <remarks>
/// Each handler is a small static method: bind the input, run one query (or one save), and turn
/// the result into an HTTP response. Input rules live in the validators; business rules live in
/// the <see cref="Product"/> entity.
/// Coming in Week 3 (moved from T1.20): <c>PUT</c> and <c>DELETE</c> with optimistic concurrency.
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

        group.MapGet("/", GetProductsAsync)
            .AddEndpointFilter<ValidationFilter<ProductQuery>>()   // 400 for bad page size, price range, sort...
            .ProducesValidationProblem()
            .WithName("GetProducts")
            .WithSummary("Search, filter, sort and page active products");

        // {id:guid} is a route constraint: "/api/products/abc" doesn't match this route at all (404),
        // so the handler only ever receives a valid Guid.
        group.MapGet("/{id:guid}", GetProductByIdAsync)
            .WithName("GetProductById")            // stable operationId → good names in the Week 2 generated client
            .WithSummary("Get one product by id")
            .WithDescription("Returns 404 (ProblemDetails) when the product doesn't exist or is inactive.");

        group.MapPost("/", CreateProductAsync)
            .AddEndpointFilter<ValidationFilter<CreateProductRequest>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .WithName("CreateProduct")
            .WithSummary("Create a product (admin)")
            .WithDescription("400 with all field errors if invalid; 409 if the SKU already exists.");

        return group;
    }

    /// <summary>
    /// <c>GET /api/products</c>: search, filter, sort and page active products (US-01, US-02).
    /// </summary>
    /// <param name="query">All query-string values in one object (<c>[AsParameters]</c>); already validated by the filter.</param>
    /// <param name="db">Catalog DbContext, injected per request.</param>
    /// <param name="options">Catalog settings (default page size).</param>
    /// <param name="cancellationToken">Cancelled if the client disconnects.</param>
    /// <returns><c>200 OK</c> with a page of products. An empty result is still 200 with <c>items: []</c>.</returns>
    /// <remarks>
    /// The query is built step by step: each optional filter adds a <c>Where</c>. Nothing runs until
    /// <c>CountAsync</c> and <c>ToListAsync</c>, so exactly two SQL statements are sent: one count, one page.
    /// </remarks>
    public static async Task<Ok<PagedResult<ProductSummaryDto>>> GetProductsAsync(
        [AsParameters] ProductQuery query,
        CatalogDbContext db,
        IOptions<CatalogOptions> options,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(options);

        var page = query.Page ?? 1;
        var pageSize = query.PageSize ?? options.Value.DefaultPageSize;

        // Start with all active products (the soft-delete query filter is applied automatically).
        IQueryable<Product> products = db.Products.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            var namePattern = LikePattern.Contains(term);                         // escaped: "100%" stays literal
            var skuPattern = LikePattern.Contains(term.ToUpperInvariant());        // SKUs are stored upper-case

            // ILIKE = case-insensitive LIKE (PostgreSQL). The trigram index makes this fast on big tables.
            products = products.Where(p =>
                EF.Functions.ILike(p.Name, namePattern, LikePattern.EscapeCharacter) ||
                EF.Functions.Like(p.Sku, skuPattern, LikePattern.EscapeCharacter));
        }

        if (query.CategoryId is not null)
        {
            products = products.Where(p => p.CategoryId == query.CategoryId);
        }

        if (query.MinPrice is not null)
        {
            products = products.Where(p => p.Price >= query.MinPrice);
        }

        if (query.MaxPrice is not null)
        {
            products = products.Where(p => p.Price <= query.MaxPrice);
        }

        // SQL #1: total matching rows (for the pager), before paging is applied.
        var totalCount = await products.CountAsync(cancellationToken);

        // Sort from a whitelist. ThenBy(Id) is a tie-breaker: products with the same price always come
        // back in the same order, so an item can't appear on two pages or on none.
        products = query.Sort switch
        {
            ProductSortOptions.PriceAscending => products.OrderBy(p => p.Price).ThenBy(p => p.Id),
            ProductSortOptions.PriceDescending => products.OrderByDescending(p => p.Price).ThenBy(p => p.Id),
            ProductSortOptions.Newest => products.OrderByDescending(p => p.CreatedAt).ThenBy(p => p.Id),
            _ => products.OrderBy(p => p.Name).ThenBy(p => p.Id)
        };

        // SQL #2: one page, only the columns the list needs (projection; category name via JOIN).
        var items = await products
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new ProductSummaryDto(
                p.Id,
                p.Sku,
                p.Name,
                p.Price,
                p.StockQuantity,
                Product.GetStockStatus(p.StockQuantity),   // C# method: OK in the final projection only
                p.CategoryId,
                p.Category.Name,
                p.ImageUrl))
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(new PagedResult<ProductSummaryDto>(items, page, pageSize, totalCount));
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

    /// <summary>
    /// <c>POST /api/products</c>: create a product (US-04). Admin-only from Week 3.
    /// </summary>
    /// <param name="request">JSON body; already validated by <see cref="ValidationFilter{T}"/>.</param>
    /// <param name="db">Catalog DbContext, injected per request.</param>
    /// <param name="timeProvider">Clock for CreatedAt/UpdatedAt (UTC).</param>
    /// <param name="cancellationToken">Cancelled if the client disconnects.</param>
    /// <returns>
    /// <c>201 Created</c> + <c>Location</c> header and the new product;
    /// <c>400</c> if the category doesn't exist; <c>409</c> if the SKU is already used.
    /// </returns>
    public static async Task<Results<Created<ProductDto>, ValidationProblem, ProblemHttpResult>> CreateProductAsync(
        CreateProductRequest request,
        CatalogDbContext db,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(timeProvider);

        // The validator checked the shape of categoryId; only the database can say whether it exists.
        var category = await db.Categories
            .AsNoTracking()
            .Where(c => c.Id == request.CategoryId)
            .Select(c => new CategoryRefDto(c.Id, c.Name))
            .FirstOrDefaultAsync(cancellationToken);

        if (category is null)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["categoryId"] = ["Category does not exist."]
            });
        }

        // The constructor enforces the business rules (it would throw if validation had missed something).
        var product = new Product(
            request.Sku,
            request.Name,
            request.Price,
            request.StockQuantity,
            request.CategoryId,
            timeProvider.GetUtcNow(),
            request.Description,
            request.ImageUrl);

        db.Products.Add(product);

        try
        {
            await db.SaveChangesAsync(cancellationToken);   // INSERT INTO catalog.products ...
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Another product already has this SKU. The unique index is the only race-free check:
            // two requests could both have seen "SKU free" a moment earlier.
            return TypedResults.Problem(
                title: "Duplicate SKU",
                detail: $"A product with SKU {product.Sku} already exists.",
                statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?> { ["code"] = "duplicate_sku" });
        }

        return TypedResults.Created($"/api/products/{product.Id}", ProductDto.FromEntity(product, category));
    }
}
