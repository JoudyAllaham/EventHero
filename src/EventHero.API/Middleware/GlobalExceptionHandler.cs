using Microsoft.AspNetCore.Diagnostics;

namespace EventHero.API.Middleware;

// The safety net: if any unexpected error happens anywhere in the API,
// it lands here instead of crashing or showing the user the code's error details.
public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) => _logger = logger;

    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        // 1) Write the full error in the log, for the developer
        _logger.LogError(exception, "Unhandled error on {Method} {Path}", context.Request.Method, context.Request.Path);

        // 2) Send the user a short, safe message with a code to find the error in the log
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(new
        {
            error = "Something went wrong on our side. Please try again.",
            traceId = context.TraceIdentifier
        }, ct);

        return true; // handled
    }
}
