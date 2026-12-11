using AuctionHub.Api.Contracts.Common;
using AuctionHub.Application.Errors;

namespace AuctionHub.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (AppException ex)
        {
            logger.LogWarning("{Code}: {Message}", ex.Code, ex.Message);

            context.Response.StatusCode = StatusFor(ex.Code);
            context.Response.ContentType = "application/json";

            object? details = ex.Code == ErrorCodes.ValidationError
                ? new { fields = ex.Details }
                : ex.Details;

            var body = new ErrorResponse(
                new ErrorInfo(ex.Code, ex.Message, details, context.TraceIdentifier),
                DateTimeOffset.UtcNow);

            await context.Response.WriteAsJsonAsync(body);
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
    private static int StatusFor(string code) => code switch
    {
        ErrorCodes.ValidationError => 400,
        ErrorCodes.Unauthenticated or ErrorCodes.InvalidCredentials => 401,
        ErrorCodes.Forbidden or ErrorCodes.AccountBlocked => 403,
        ErrorCodes.NotFound => 404,
        ErrorCodes.InternalError => 500,
        _ => 409
    };
}
