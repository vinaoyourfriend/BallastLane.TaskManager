using BallastLane.Api.Errors;
using Microsoft.AspNetCore.Http;

namespace BallastLane.Tests.Api;

public class ExceptionHandlerTests
{
    [Fact]
    public async Task Programming_errors_are_not_mapped_to_client_validation_failures()
    {
        var handler = new DomainValidationExceptionHandler();
        foreach (var error in new Exception[] { new ArgumentException("Programming error"), new InvalidOperationException() })
        {
            var context = new DefaultHttpContext();
            Assert.False(await handler.TryHandleAsync(context, error, CancellationToken.None));
            Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        }
    }
}
