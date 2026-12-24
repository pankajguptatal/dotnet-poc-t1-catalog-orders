using FluentValidation;
using Microsoft.Extensions.Options;
using ShopLite.Api.Catalog.Contracts;
using ShopLite.Api.Catalog.Options;

namespace ShopLite.Api.Catalog.Validation;

/// <summary>
/// Rules for the product search query string (US-01, US-02). A broken rule returns 400 with
/// the field name and message, e.g. <c>{ "pageSize": ["Page size must be between 1 and 50."] }</c>.
/// </summary>
public sealed class ProductQueryValidator : AbstractValidator<ProductQuery>
{
    /// <summary>Longest search text accepted; protects the database from huge patterns.</summary>
    public const int SearchMaxLength = 100;

    /// <summary>
    /// Defines the rules. Page-size limits come from configuration (Catalog:MaxPageSize),
    /// which is why the validator takes <see cref="IOptions{TOptions}"/> from DI.
    /// </summary>
    public ProductQueryValidator(IOptions<CatalogOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var maxPageSize = options.Value.MaxPageSize;

        RuleFor(q => q.Search)
            .MaximumLength(SearchMaxLength);

        RuleFor(q => q.Page)
            .GreaterThanOrEqualTo(1)
            .When(q => q.Page is not null)
            .WithMessage("Page must be 1 or greater.");

        RuleFor(q => q.PageSize)
            .InclusiveBetween(1, maxPageSize)
            .When(q => q.PageSize is not null)
            .WithMessage($"Page size must be between 1 and {maxPageSize}.");

        RuleFor(q => q.MinPrice)
            .GreaterThanOrEqualTo(0)
            .When(q => q.MinPrice is not null);

        RuleFor(q => q.MaxPrice)
            .GreaterThanOrEqualTo(0)
            .When(q => q.MaxPrice is not null);

        // Cross-field rule: reported on minPrice so the UI can show it next to that input.
        RuleFor(q => q.MinPrice)
            .Must((query, minPrice) => minPrice <= query.MaxPrice)
            .When(q => q.MinPrice is not null && q.MaxPrice is not null)
            .WithMessage("Minimum price cannot be greater than maximum price.");

        RuleFor(q => q.Sort)
            .Must(sort => ProductSortOptions.All.Contains(sort!))
            .When(q => q.Sort is not null)
            .WithMessage($"Sort must be one of: {string.Join(", ", ProductSortOptions.All)}.");
    }
}
