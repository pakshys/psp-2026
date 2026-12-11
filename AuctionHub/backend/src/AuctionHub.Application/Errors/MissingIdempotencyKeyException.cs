namespace AuctionHub.Application.Errors;

public class MissingIdempotencyKeyException()
    : AppException(
        ErrorCodes.MissingIdempotencyKey,
        "Missing idempotency key"
    );