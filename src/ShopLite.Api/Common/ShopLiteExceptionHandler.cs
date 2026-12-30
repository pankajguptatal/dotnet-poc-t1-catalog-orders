using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ShopLite.Api.Common;

/// <summary>
/// Turns unhandled exceptions into ProblemDetails responses (TRD §7.1).
/// Expected failures (not found, duplicate SKU, stock) are returned as results by services, not thrown.
/// </summary>
public sealed partial class ShopLiteExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<ShopLiteExceptionHandler> logger) : IExceptionHandler
{
    private const int ClientClosedRequest = 499;

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // The client went away: nothing to send, and it is not an error worth logging.
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            httpContext.Response.StatusCode = ClientClosedRequest;
            return true;
        }

        var (status, title) = exception switch
        {
            // ASP.NET could not read the request: "?page=abc", broken JSON, a body that is too large...
            // The exception carries the right 4xx status. (Thrown in Development; elsewhere ASP.NET answers 400 itself.)
            BadHttpRequestException badRequest => (badRequest.StatusCode, "Invalid request"),
            ArgumentException => (StatusCodes.Status400BadRequest, "Invalid request"),   // a domain invariant was broken
            // T1.20: DbUpdateConcurrencyException => (409, "The resource was changed by someone else")
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred")
        };

        if (status >= StatusCodes.Status500InternalServerError)
        {
            LogUnhandled(logger, exception, httpContext.Request.Method, httpContext.Request.Path);
        }

        httpContext.Response.StatusCode = status;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = status < StatusCodes.Status500InternalServerError ? exception.Message : null   // never leak internals on 500
            }
        });
    }

    [LoggerMessage(EventId = 5000, Level = LogLevel.Error, Message = "Unhandled exception for {Method} {Path}")]
    private static partial void LogUnhandled(ILogger logger, Exception exception, string method, string path);
}
