using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using ShopLite.Api.Catalog.Contracts;
using ShopLite.Api.Catalog.Data;

namespace ShopLite.Api.Catalog.Endpoints;

/// <summary>
/// Minimal API endpoints under <c>/api/categories</c>.
/// Coming next: <c>POST /api/categories</c> for admins (US-06).
/// </summary>
public static class CategoryEndpoints
{
    /// <summary>
    /// Registers the category endpoints on the <c>/api/categories</c> route group.
    /// </summary>
    /// <param name="group">The route group created in <see cref="CatalogEndpoints"/>.</param>
    /// <returns>The same group, so calls can be chained.</returns>
    public static RouteGroupBuilder MapCategoryEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        group.MapGet("/", GetCategoriesAsync)
            .WithName("GetCategories")
            .WithSummary("List all categories with their number of active products");

        return group;
    }

    /// <summary>
    /// <c>GET /api/categories</c>: every category, sorted by name, with its active product count (US-06).
    /// Used by the product filter dropdown in the Week 2 UI.
    /// </summary>
    /// <param name="db">Catalog DbContext, injected per request.</param>
    /// <param name="cancellationToken">Cancelled if the client disconnects.</param>
    /// <returns><c>200 OK</c> with the list (an empty list if there are no categories, never 404).</returns>
    public static async Task<Ok<IReadOnlyList<CategoryDto>>> GetCategoriesAsync(
        CatalogDbContext db,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);

        // One SQL query. The product count is a correlated subquery:
        //   SELECT c.id, c.name, (SELECT count(*) FROM catalog.products p WHERE p.category_id = c.id AND p.is_active)
        // The soft-delete filter applies inside the subquery too, so only active products are counted.
        var categories = await db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto(
                c.Id,
                c.Name,
                db.Products.Count(p => p.CategoryId == c.Id)))
            .ToListAsync(cancellationToken);

        // IReadOnlyList in the signature: callers get a read-only view, not a mutable List.
        return TypedResults.Ok<IReadOnlyList<CategoryDto>>(categories);
    }
}
