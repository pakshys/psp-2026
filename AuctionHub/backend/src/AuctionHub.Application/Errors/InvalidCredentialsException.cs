namespace AuctionHub.Application.Errors;

public class InvalidCredentialsException()
    : AppException(
        ErrorCodes.InvalidCredentials,
        "Invalid email or password"
    );