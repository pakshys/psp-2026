namespace AuctionHub.Application.Errors;

public class InvalidStateException(string message = "The auction is not in a state that allows this action.")
    : AppException(ErrorCodes.InvalidState, message);
