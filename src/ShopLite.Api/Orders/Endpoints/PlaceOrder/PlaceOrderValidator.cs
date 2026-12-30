using FastEndpoints;
using FluentValidation;
using ShopLite.Api.Orders.Domain;
// FastEndpoints also has a type named "Order"; this alias makes "Order" mean our domain entity in this file.
using Order = ShopLite.Api.Orders.Domain.Order;

namespace ShopLite.Api.Orders.Endpoints.PlaceOrder;

/// <summary>
/// Rules for <see cref="PlaceOrderRequest"/>. FastEndpoints finds this class automatically (it inherits
/// <c>Validator&lt;PlaceOrderRequest&gt;</c>) and runs it before the endpoint; failures → 400 with all errors.
/// </summary>
public sealed class PlaceOrderValidator : Validator<PlaceOrderRequest>
{
    /// <summary>Defines the rules, reusing the <see cref="Order"/> and <see cref="OrderItem"/> limits.</summary>
    public PlaceOrderValidator()
    {
        RuleFor(r => r.Items)
            .Cascade(CascadeMode.Stop)          // if "items" is missing/null, don't run the Count check
            .NotEmpty()
            .WithMessage("An order needs at least one item.")
            .Must(items => items.Count <= Order.MaxLines)
            .WithMessage($"An order can have at most {Order.MaxLines} lines.");

        // Rules for every line; errors are reported as "items[0].quantity" etc.
        RuleForEach(r => r.Items).ChildRules(line =>
        {
            line.RuleFor(l => l.ProductId)
                .NotEmpty()
                .WithMessage("Product is required.");

            line.RuleFor(l => l.Quantity)
                .InclusiveBetween(OrderItem.MinQuantity, OrderItem.MaxQuantity)
                .WithMessage($"Quantity must be {OrderItem.MinQuantity}-{OrderItem.MaxQuantity}.");
        });
    }
}
