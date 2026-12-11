namespace AuctionHub.Application.Errors;

public class CsrfInvalidException()
    : AppException(
        ErrorCodes.CsrfInvalid,
        "CSRF token is invalid"
    );