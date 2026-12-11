namespace AuctionHub.Application.Errors;

public class AppValidationException(Dictionary<string, string> fields)
    : AppException(
        ErrorCodes.ValidationError,
        "Validation failed",
        fields
        );