namespace AuctionHub.Application.Errors;

public class UnauthenticatedException()
    : AppException(
        ErrorCodes.Unauthenticated,
        "Failed to authenticate"
    );