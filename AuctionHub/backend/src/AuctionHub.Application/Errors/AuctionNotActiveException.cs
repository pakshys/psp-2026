namespace AuctionHub.Application.Errors;

public class AuctionNotActiveException()
    : AppException(
        ErrorCodes.AuctionNotActive,
        "Auction is not active"
    );