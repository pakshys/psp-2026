namespace AuctionHub.Application.Errors;

public class ForbiddenException()
    : AppException(
        ErrorCodes.Forbidden,
        "You cannot do this action"
    );