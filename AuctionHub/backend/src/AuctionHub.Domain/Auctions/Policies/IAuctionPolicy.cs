// Interface? Section 12

public interface IAuctionPolicy
{
    AuctionType Type { get; }
    OfferKind OfferKind { get; }
    List<AuctionError> ValidateConfig(AuctionPriceConfig config, DateTimeOffset? startAt, DateTimeOffset? endAt);

    AuctionError? ValidateOffer(AuctionPriceConfig config, List<Offer> existingOffers, long amountCents, Guid bidderId, DateTimeOffset now, DateTimeOffset startAt, DateTimeOffset endAt);
    AuctionResult Settle(Guid auctionId, List<Offer> offers, DateTimeOffset now);
    
}