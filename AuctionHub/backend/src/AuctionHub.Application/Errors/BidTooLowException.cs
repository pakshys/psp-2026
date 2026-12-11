namespace AuctionHub.Application.Errors;

public class BidTooLowException(Dictionary<string, string> fields)
    : AppException(
        ErrorCodes.BidTooLow,
        "Bid is too low",
        fields
        );