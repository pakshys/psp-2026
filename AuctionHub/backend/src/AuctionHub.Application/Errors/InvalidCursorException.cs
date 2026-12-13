namespace AuctionHub.Application.Errors;

public class InvalidCursorException()
    : AppException(
        ErrorCodes.InvalidCursor,
        "Invalid cursor"
    );