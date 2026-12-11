namespace AuctionHub.Application.Errors;

public class EmailExistsException()
    : AppException(
        ErrorCodes.EmailExists,
        "Email is already registered"
        );