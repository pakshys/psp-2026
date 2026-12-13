// Policy, Section 5.3

public class SealedPolicy : IAuctionPolicy
{
    public AuctionType Type => AuctionType.SEALED;

    public OfferKind OfferKind => OfferKind.SEALED;

    public List<AuctionError> ValidateConfig(AuctionPriceConfig config, DateTimeOffset? startAt, DateTimeOffset? endAt)
    {
        List<AuctionError> errors = new List<AuctionError>();
        if (config.MinimumOfferCents is null)
        {
            errors.Add(AuctionError.Validation("minimum offer is required", "pricing.minimumOfferCents"));
        }
        else if (config.MinimumOfferCents <= 0 || config.MinimumOfferCents > AuctionLimits.MaxPriceCents)
        {
            errors.Add(AuctionError.Validation($"minimum offer must be between 1 and {AuctionLimits.MaxPriceCents}", "pricing.minimumOfferCents"));
        }

        // Fields of other auction types must stay empty
        PriceConfigChecks.RejectIfSet(config.StartingPriceCents, "starting price", "pricing.startingPriceCents", Type, errors);
        PriceConfigChecks.RejectIfSet(config.IncrementCents, "increment", "pricing.incrementCents", Type, errors);
        PriceConfigChecks.RejectIfSet(config.FloorPriceCents, "floor price", "pricing.floorPriceCents", Type, errors);
        PriceConfigChecks.RejectIfSet(config.DecrementCents, "decrement", "pricing.decrementCents", Type, errors);
        PriceConfigChecks.RejectIfSet(config.StepSeconds, "step seconds", "pricing.stepSeconds", Type, errors);

        return errors;
    }

    public AuctionError? ValidateOffer(
        AuctionPriceConfig config, 
        List<Offer> existingOffers, 
        long amountCents, 
        Guid bidderId, 
        DateTimeOffset now, 
        DateTimeOffset startAt, 
        DateTimeOffset endAt)
    {
        Offer? offerFromSameUser = existingOffers.Find(o => o.BidderId == bidderId);
        if (offerFromSameUser is not null)
        {
            return AuctionError.OfferExists();
        }
        if (amountCents < config.MinimumOfferCents!.Value)
        {
            return AuctionError.BidTooLow(config.MinimumOfferCents!.Value);
        }
        if (amountCents > AuctionLimits.MaxPriceCents)
        {
            return AuctionError.PriceLimit();
        }
        return null;
    }
    public AuctionResult Settle(Guid auctionId, List<Offer> offers, DateTimeOffset now)
    {
        Offer? winningOffer = offers.OrderByDescending(o => o.AmountCents).ThenBy(o => o.Sequence).FirstOrDefault();
        if (winningOffer is null)
        {
            return AuctionResult.Unsold(auctionId, now);
        }
        else
        {
            return AuctionResult.Sold(auctionId, now, winningOffer);
        }
    }

}