using AuctionHub.Api.Contracts.Common;
using AuctionHub.Application.Errors;

namespace AuctionHub.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger)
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

            // Section 16.3: validation details are a map of field names under "fields".
            object? details = ex.Code == ErrorCodes.ValidationError
                ? new { fields = ex.Details }
                : ex.Details;

            await Write(context, StatusFor(ex.Code), ex.Code, ex.Message, details);
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "Unhandled API exception for {Method} {Path}",
                context.Request.Method,
                context.Request.Path);

            await Write(context, 500, "INTERNAL_ERROR", "An unexpected error occured", null);
        }
    }

    private static int StatusFor(string code) => code switch
    {
        ErrorCodes.ValidationError or ErrorCodes.InvalidCursor or ErrorCodes.MissingIdempotencyKey => 400,
        ErrorCodes.Unauthenticated or ErrorCodes.InvalidCredentials => 401,
        ErrorCodes.Forbidden or ErrorCodes.AccountBlocked or ErrorCodes.CsrfInvalid => 403,
        ErrorCodes.NotFound => 404,
        ErrorCodes.EmailExists or ErrorCodes.InvalidState or ErrorCodes.AuctionNotActive
            or ErrorCodes.BidTooLow or ErrorCodes.PriceChanged or ErrorCodes.OfferExists
            or ErrorCodes.IdempotencyConflict or ErrorCodes.PriceLimit => 409,
        ErrorCodes.PayloadTooLarge => 413,
        ErrorCodes.UnsupportedMediaType => 415,
        ErrorCodes.RateLimited => 429,
        ErrorCodes.ServiceUnavailable => 503,
        _ => 500
    };

    private static Task Write(HttpContext context, int status, string code, string message, object? details)
    {
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(new ErrorResponse(
            new ErrorInfo(code, message, details, context.TraceIdentifier),
            DateTimeOffset.UtcNow
        ));
    }
}
