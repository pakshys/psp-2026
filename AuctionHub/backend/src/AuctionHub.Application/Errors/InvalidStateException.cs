namespace AuctionHub.Application.Errors;

public class InvalidStateException()
    : AppException(
        ErrorCodes.InvalidState,
        "Invalid state"
    );