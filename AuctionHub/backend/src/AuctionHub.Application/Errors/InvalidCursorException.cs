namespace AuctionHub.Application.Errors;

public class InvalidCursor()
    : AppException(
        ErrorCodes.InvalidCursor,
        "Invalid cursor"
    );