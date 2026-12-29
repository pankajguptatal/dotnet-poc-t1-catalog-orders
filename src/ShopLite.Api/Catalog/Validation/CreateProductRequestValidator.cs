using FluentValidation;
using ShopLite.Api.Catalog.Contracts;
using ShopLite.Api.Catalog.Domain;

namespace ShopLite.Api.Catalog.Validation;

/// <summary>
/// Rules for <c>POST /api/products</c> (US-04). Mirrors the <see cref="Product"/> entity's invariants,
/// reusing its constants and its SKU rule, so the API and the domain can never disagree.
/// </summary>
/// <remarks>
/// Not checked here: "SKU is unique" and "category exists". Those need the database; the handler
/// checks the category, and the unique index catches duplicate SKUs (race-free).
/// </remarks>
public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    /// <summary>Defines the rules. Each failing rule adds one message under its field name.</summary>
    public CreateProductRequestValidator()
    {
        RuleFor(r => r.Sku)
            .Cascade(CascadeMode.Stop)                         // stop at the first failure for this field
            .NotEmpty()
            .Must(Product.IsValidSku)
            .WithMessage("SKU must be 3-32 characters: letters, digits and dashes.");

        RuleFor(r => r.Name)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(name => name.Trim().Length is >= Product.NameMinLength and <= Product.NameMaxLength)
            .WithMessage($"Name must be {Product.NameMinLength}-{Product.NameMaxLength} characters.");

        RuleFor(r => r.Price)
            .GreaterThan(0)
            .LessThanOrEqualTo(Product.MaxPrice)
            .PrecisionScale(10, 2, ignoreTrailingZeros: true)  // at most 2 decimal places (₹10.99, not ₹10.999)
            .WithMessage($"Price must be greater than 0 and at most {Product.MaxPrice}, with at most 2 decimal places.")
            .WithName("Price");                                // the name used in messages; the UI shows them to the user

        RuleFor(r => r.StockQuantity)
            .InclusiveBetween(0, Product.MaxStock)
            .WithName("Stock quantity");

        RuleFor(r => r.CategoryId)
            .NotEmpty()
            .WithMessage("Category is required.");

        RuleFor(r => r.ImageUrl)
            .MaximumLength(Product.ImageUrlMaxLength)
            .Must(BeAbsoluteHttpUrl)
            .When(r => !string.IsNullOrWhiteSpace(r.ImageUrl))
            .WithMessage("Image URL must be an absolute http or https URL.");
    }

    /// <summary>True for absolute <c>http://</c> or <c>https://</c> URLs.</summary>
    private static bool BeAbsoluteHttpUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
