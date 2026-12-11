namespace AuctionHub.Application.Errors;

public class PriceChangedException(Dictionary<string, string> fields)
    : AppException(
        ErrorCodes.PriceChanged,
        "Price changed",
        fields
        );