namespace AuctionHub.Application.Errors;

public class ServiceUnavailableException()
    : AppException(
        ErrorCodes.ServiceUnavailable,
        "Service is unavailable"
    );