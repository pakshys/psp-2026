// Model, Section 16.3

public enum AuctionErrorCode
{
    VALIDATION_ERROR,
    AUCTION_NOT_ACTIVE,
    BID_TOO_LOW,
    PRICE_CHANGED,
    OFFER_EXISTS,
    PRICE_LIMIT,
    INVALID_STATE,
    FORBIDDEN
}

public record AuctionError(AuctionErrorCode Code, string Message, long? AmountCents = null, string? Field = null)
{
    // AmountCents carries minimumBidCents for BidTooLow and currentPriceCents for PriceChanged.

    public static AuctionError Validation(string message, string? field = null) =>
        new(AuctionErrorCode.VALIDATION_ERROR, message, Field: field);

    public static AuctionError NotActive() =>
        new(AuctionErrorCode.AUCTION_NOT_ACTIVE, "Auction is not active.");

    public static AuctionError BidTooLow(long minimumBidCents) =>
        new(AuctionErrorCode.BID_TOO_LOW, $"Minimum bid is {minimumBidCents} cents.", minimumBidCents);

    public static AuctionError PriceChanged(long currentPriceCents) =>
        new(AuctionErrorCode.PRICE_CHANGED, $"Price has changed to {currentPriceCents} cents.", currentPriceCents);

    public static AuctionError OfferExists() =>
        new(AuctionErrorCode.OFFER_EXISTS, "You have already submitted an offer for this auction.");

    public static AuctionError PriceLimit() =>
        new(AuctionErrorCode.PRICE_LIMIT, "Price limit reached.");

    public static AuctionError InvalidState(string message = "The auction is not in a state that allows this action.") =>
        new(AuctionErrorCode.INVALID_STATE, message);

    public static AuctionError Forbidden(string message = "You are not allowed to perform this action.") =>
        new(AuctionErrorCode.FORBIDDEN, message);
}
