namespace AuctionHub.Application.Errors;

public class OfferExistsException()
    : AppException(
        ErrorCodes.OfferExists,
        "Offer already exists"
    );