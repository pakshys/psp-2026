namespace AuctionHub.Application.Errors;

public class UnsupportedMediaTypeException()
    : AppException(
        ErrorCodes.UnsupportedMediaType,
        "Unsupported media type"
    );