namespace AuctionHub.Application.Errors;

public class PayloadTooLargeException()
    : AppException(
        ErrorCodes.PayloadTooLarge,
        "Payload is too large"
    );