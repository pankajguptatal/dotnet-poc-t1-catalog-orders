using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using ShopLite.Api.Common;

namespace ShopLite.UnitTests.Common;

[TestClass]
public sealed class ShopLiteExceptionHandlerTests
{
    [TestMethod]
    public async Task TryHandleAsync_WhenRequestCannotBeRead_KeepsItsStatusCode()
    {
        var exception = new BadHttpRequestException("Failed to bind parameter", StatusCodes.Status400BadRequest);

        Assert.AreEqual(StatusCodes.Status400BadRequest, await HandleAsync(exception));
    }

    [TestMethod]
    public async Task TryHandleAsync_WhenExceptionIsUnexpected_Returns500()
    {
        Assert.AreEqual(StatusCodes.Status500InternalServerError, await HandleAsync(new InvalidOperationException("bug")));
    }

    private static async Task<int> HandleAsync(Exception exception)
    {
        var handler = new ShopLiteExceptionHandler(
            Substitute.For<IProblemDetailsService>(),
            NullLogger<ShopLiteExceptionHandler>.Instance);
        var httpContext = new DefaultHttpContext();

        await handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

        return httpContext.Response.StatusCode;
    }
}
