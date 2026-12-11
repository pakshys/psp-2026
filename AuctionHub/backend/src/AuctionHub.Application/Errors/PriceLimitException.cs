namespace AuctionHub.Application.Errors;

public class PriceLimitException()
    : AppException(
        ErrorCodes.PriceLimit,
        "Price limit"
    );