using AuctionHub.Api.Contracts.Common;

namespace AuctionHub.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "Unhandled API exception for {Method} {Path}",
                context.Request.Method,
                context.Request.Path);

            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json";

            var body = new ErrorResponse(
                new ErrorInfo("INTERNAL_ERROR", "An unexpected error occurred.", null, context.TraceIdentifier),
                DateTimeOffset.UtcNow);

            await context.Response.WriteAsJsonAsync(body);
        }
    }
}
