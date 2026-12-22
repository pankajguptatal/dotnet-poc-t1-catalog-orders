namespace ShopLite.Api.Catalog.Endpoints;

/// <summary>Maps the Catalog module's minimal API endpoints. Keeps Program.cs short.</summary>
public static class CatalogEndpoints
{
    public static IEndpointRouteBuilder MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        // Route groups share a prefix and OpenAPI tag. Endpoints arrive in:
        //   T1.15  GET /api/products/{id}, GET /api/categories
        //   T1.18  GET /api/products (search, filter, sort, paging)
        //   T1.19+ POST / PUT / DELETE /api/products, POST /api/categories
        _ = app.MapGroup("/api/products").WithTags("Products");
        _ = app.MapGroup("/api/categories").WithTags("Categories");

        return app;
    }
}
