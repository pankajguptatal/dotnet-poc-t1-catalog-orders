namespace ShopLite.Api.Orders.Endpoints.ListMyOrders;

/// <summary>Query string of <c>GET /api/orders?page=1&amp;pageSize=10</c>. Both optional.</summary>
public sealed class ListMyOrdersRequest
{
    /// <summary>Default page size for "My orders".</summary>
    public const int DefaultPageSize = 10;

    /// <summary>Largest allowed page size.</summary>
    public const int MaxPageSize = 50;

    /// <summary>1-based page number (default 1).</summary>
    public int? Page { get; init; }

    /// <summary>Orders per page (default 10, max 50).</summary>
    public int? PageSize { get; init; }
}
