// Policy, Section 5.1

public class AscendingPolicy : IAuctionPolicy
{
    public AuctionType Type => AuctionType.ASCENDING;

    public OfferKind OfferKind => OfferKind.BID;

    public List<AuctionError> ValidateConfig(AuctionPriceConfig config, DateTimeOffset? startAt, DateTimeOffset? endAt)
    {
        List<AuctionError> errors = new List<AuctionError>();
        if (config.StartingPriceCents is null)
        {
            errors.Add(AuctionError.Validation("starting price is required", "pricing.startingPriceCents"));
        }
        else if (config.StartingPriceCents <= 0 || config.StartingPriceCents > AuctionLimits.MaxPriceCents)
        {
            errors.Add(AuctionError.Validation($"starting price must be between 1 and {AuctionLimits.MaxPriceCents}", "pricing.startingPriceCents"));
        }

        if (config.IncrementCents is null)
        {
            errors.Add(AuctionError.Validation("minimum increment is required", "pricing.incrementCents"));
        }
        else if (config.IncrementCents <= 0 || config.IncrementCents > AuctionLimits.MaxPriceCents)
        {
            errors.Add(AuctionError.Validation($"minimum increment must be between 1 and {AuctionLimits.MaxPriceCents}", "pricing.incrementCents"));
        }

        // Fields of other auction types must stay empty
        PriceConfigChecks.RejectIfSet(config.FloorPriceCents, "floor price", "pricing.floorPriceCents", Type, errors);
        PriceConfigChecks.RejectIfSet(config.DecrementCents, "decrement", "pricing.decrementCents", Type, errors);
        PriceConfigChecks.RejectIfSet(config.StepSeconds, "step seconds", "pricing.stepSeconds", Type, errors);
        PriceConfigChecks.RejectIfSet(config.MinimumOfferCents, "minimum offer", "pricing.minimumOfferCents", Type, errors);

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
        long minBid = config.StartingPriceCents!.Value;

        if (existingOffers.Count != 0)
        {
            minBid = existingOffers.Max(o => o.AmountCents) + config.IncrementCents!.Value;
        }

        if (minBid > AuctionLimits.MaxPriceCents)
        {
            return AuctionError.PriceLimit();    
        }
        
        if (amountCents < minBid)
        {
            return AuctionError.BidTooLow(minBid);
        }

        if (AuctionLimits.MaxPriceCents < amountCents)
        {
            return AuctionError.PriceLimit();
        }

        return null;
    }

    public AuctionResult Settle(Guid auctionId, List<Offer> offers, DateTimeOffset now)
    {
        if (offers.Count == 0)
        {
            return AuctionResult.Unsold(auctionId, now);
        }
        Offer winningOffer = offers.MaxBy( o => o.AmountCents)!;
        return AuctionResult.Sold(auctionId, now, winningOffer);
    }

}