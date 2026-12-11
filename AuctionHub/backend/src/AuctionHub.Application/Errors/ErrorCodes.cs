using System.Data;

namespace AuctionHub.Application.Errors;

public static class ErrorCodes
{
    public const string ValidationError = "VALIDATION_ERROR";
    public const string InvalidCursor = "INVALID_CURSOR";
    public const string MissingIdempotencyKey = "MISSING_IDEMPOTENCY_KEY";
    public const string Unauthenticated = "UNAUTHENTICATED";
    public const string Forbidden = "FORBIDDEN";
    public const string AccountBlocked = "ACCOUNT_BLOCKED";
    public const string CsrfInvalid = "CSRF_INVALID";
    public const string InvalidCredentials = "INVALID_CREDENTIALS"; // 401, not in spec.
    public const string NotFound = "NOT_FOUND";
    public const string PayloadTooLarge = "PAYLOAD_TOO_LARGE";
    public const string InvalidState = "INVALID_STATE";
    public const string AuctionNotActive = "AUCTION_NOT_ACTIVE";
    public const string BidTooLow = "BID_TOO_LOW";
    public const string PriceChanged = "PRICE_CHANGED";
    public const string OfferExists = "OFFER_EXISTS";
    public const string IdempotencyConflict = "IDEMPOTENCY_CONFLICT";
    public const string EmailExists = "EMAIL_EXISTS";
    public const string PriceLimit = "PRICE_LIMIT";
    public const string UnsupportedMediaType = "UNSUPPORTED_MEDIA_TYPE";
    public const string RateLimited = "RATE_LIMITED";
    public const string InternalError = "INTERNAL_ERROR";
    public const string ServiceUnavailable = "SERVICE_UNAVAILABLE";
}