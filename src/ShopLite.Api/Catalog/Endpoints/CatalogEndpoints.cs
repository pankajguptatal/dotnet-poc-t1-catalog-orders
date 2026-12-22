namespace ShopLite.Api.Catalog.Endpoints;

/// <summary>
/// Entry point that maps every Catalog module endpoint. Program.cs calls only this one method,
/// so Program.cs stays short and the Catalog module owns its own routes.
/// </summary>
public static class CatalogEndpoints
{
    /// <summary>
    /// Creates the Catalog route groups and registers their endpoints.
    /// </summary>
    /// <param name="app">The application's endpoint builder (the <c>WebApplication</c>).</param>
    /// <returns>The same builder, so calls can be chained.</returns>
    /// <remarks>
    /// A route group shares a URL prefix and settings (an OpenAPI tag now; in Week 3 also
    /// <c>RequireAuthorization()</c> for admin-only endpoints) across all endpoints inside it.
    /// </remarks>
    public static IEndpointRouteBuilder MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapGroup("/api/products")
            .WithTags("Products")
            .MapProductEndpoints();

        app.MapGroup("/api/categories")
            .WithTags("Categories")
            .MapCategoryEndpoints();

        return app;
    }
}
