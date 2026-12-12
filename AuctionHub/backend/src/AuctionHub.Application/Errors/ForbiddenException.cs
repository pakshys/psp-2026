namespace AuctionHub.Application.Errors;

public class ForbiddenException(string message = "You cannot do this action")
    : AppException(ErrorCodes.Forbidden, message);
