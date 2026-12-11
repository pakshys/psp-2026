namespace AuctionHub.Application.Errors;

public class InternalErrorException()
    : AppException(
        ErrorCodes.InternalError,
        "Something went wrong"
    );