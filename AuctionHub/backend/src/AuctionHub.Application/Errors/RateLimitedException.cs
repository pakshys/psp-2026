namespace AuctionHub.Application.Errors;

public class RateLimitedException()
    : AppException(
        ErrorCodes.RateLimited,
        "Rate limited"
    );