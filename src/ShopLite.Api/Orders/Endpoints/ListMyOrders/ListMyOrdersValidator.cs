using FastEndpoints;
using FluentValidation;

namespace ShopLite.Api.Orders.Endpoints.ListMyOrders;

/// <summary>Rules for the "My orders" query string (auto-discovered by FastEndpoints).</summary>
public sealed class ListMyOrdersValidator : Validator<ListMyOrdersRequest>
{
    /// <summary>Defines the rules.</summary>
    public ListMyOrdersValidator()
    {
        RuleFor(r => r.Page)
            .GreaterThanOrEqualTo(1)
            .When(r => r.Page is not null);

        RuleFor(r => r.PageSize)
            .InclusiveBetween(1, ListMyOrdersRequest.MaxPageSize)
            .When(r => r.PageSize is not null);
    }
}
