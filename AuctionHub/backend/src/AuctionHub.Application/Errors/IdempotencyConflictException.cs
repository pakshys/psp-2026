namespace AuctionHub.Application.Errors;

public class IdempotencyConflictException()
    : AppException(
        ErrorCodes.IdempotencyConflict,
        "Idempotency conflict"
    );