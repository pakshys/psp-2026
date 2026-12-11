namespace AuctionHub.Application.Errors;

public class NotFoundException()
    : AppException(
        ErrorCodes.NotFound,
        "Not found"
    );