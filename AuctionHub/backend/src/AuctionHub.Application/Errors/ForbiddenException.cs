namespace AuctionHub.Application.Errors;

public class ForbiddenException(string message = "No access to this action")
    : AppException(ErrorCodes.Forbidden, message);