namespace AuctionHub.Application.Errors;

public class AccountBlockedException()
    : AppException(
        ErrorCodes.AccountBlocked,
        "Account is blocked"
    );