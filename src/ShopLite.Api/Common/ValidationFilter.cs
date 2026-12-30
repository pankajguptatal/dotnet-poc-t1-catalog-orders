using System.Text.Json;
using FluentValidation;

namespace ShopLite.Api.Common;

/// <summary>
/// Minimal API endpoint filter that validates the handler's <typeparamref name="T"/> argument with
/// FluentValidation before the handler runs.
/// </summary>
/// <remarks>
/// <para>Flow: bind request → <b>this filter</b> → handler. If validation fails, the handler never runs
/// and the client gets <c>400</c> ValidationProblemDetails with <b>all</b> field errors at once.</para>
/// <para>Usage: <c>.AddEndpointFilter&lt;ValidationFilter&lt;CreateProductRequest&gt;&gt;()</c>.
/// The validator comes from DI (registered with <c>AddValidatorsFromAssemblyContaining</c>).</para>
/// </remarks>
/// <typeparam name="T">The request type to validate (JSON body or an <c>[AsParameters]</c> query object).</typeparam>
public sealed class ValidationFilter<T>(IValidator<T> validator) : IEndpointFilter
    where T : class
{
    /// <summary>Runs the validator; returns 400 on failure or calls the next step (the handler) on success.</summary>
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        // Find the argument of type T among the handler's arguments (works for any endpoint).
        var argument = context.Arguments.OfType<T>().FirstOrDefault();
        if (argument is null)
        {
            // Nothing to validate (e.g. empty body). Model binding has already produced a 400 in that case.
            return await next(context);
        }

        var result = await validator.ValidateAsync(argument, context.HttpContext.RequestAborted);
        if (result.IsValid)
        {
            return await next(context);
        }

        // Group messages by field. Field names are camelCased ("StockQuantity" → "stockQuantity")
        // so they match the JSON property names the client sent.
        var errors = result.Errors
            .GroupBy(error => JsonNamingPolicy.CamelCase.ConvertName(error.PropertyName))
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.ErrorMessage).Distinct().ToArray());

        return TypedResults.ValidationProblem(errors);
    }
}
