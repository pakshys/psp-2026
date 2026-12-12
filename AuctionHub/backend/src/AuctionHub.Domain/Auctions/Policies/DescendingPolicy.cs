// Policy, Section 5.2
public class DescendingPolicy : IAuctionPolicy
{
    public AuctionType Type => AuctionType.DESCENDING;

    public OfferKind OfferKind => OfferKind.PURCHASE;

    public List<AuctionError> ValidateConfig(AuctionPriceConfig config, DateTimeOffset? startAt, DateTimeOffset? endAt)
    {
        List<AuctionError> errors = new List<AuctionError>();
        bool startOk = CheckPrice(config.StartingPriceCents, "starting price", "pricing.startingPriceCents", errors);
        bool floorOk = CheckPrice(config.FloorPriceCents, "floor price", "pricing.floorPriceCents", errors);
        bool decrementOk = CheckPrice(config.DecrementCents, "decrement", "pricing.decrementCents", errors);

        bool stepOk = false;
        if (config.StepSeconds is null)
        {
            errors.Add(AuctionError.Validation("step seconds is required", "pricing.stepSeconds"));
        }
        else if (config.StepSeconds < AuctionLimits.MinStepSeconds || config.StepSeconds > AuctionLimits.MaxStepSeconds)
        {
            errors.Add(AuctionError.Validation(
                $"step seconds must be between {AuctionLimits.MinStepSeconds} and {AuctionLimits.MaxStepSeconds}", "pricing.stepSeconds"));
        }
        else
        {
            stepOk = true;
        }

        // Starting price must exceed the floor.
        bool startAboveFloor = false;
        if (startOk && floorOk)
        {
            if (config.StartingPriceCents <= config.FloorPriceCents)
                errors.Add(AuctionError.Validation("starting price must be greater than floor price", "pricing.startingPriceCents"));
            else
                startAboveFloor = true;
        }

        // The floor must be reached strictly before the deadline:
        // ceil((start - floor) / decrement) * stepSeconds < endAt - startAt
        // Skipped while the schedule is incomplete; Auction.Publish reports the missing dates.
        if (startAboveFloor && decrementOk && stepOk && startAt is not null && endAt is not null)
        {
            long drop = config.StartingPriceCents!.Value - config.FloorPriceCents!.Value;
            long decrement = config.DecrementCents!.Value;
            long stepsToFloor = drop / decrement;
            if (drop % decrement != 0)
                stepsToFloor++;
            long secondsToFloor = stepsToFloor * config.StepSeconds!.Value;

            if (secondsToFloor >= (endAt.Value - startAt.Value).TotalSeconds)
                errors.Add(AuctionError.Validation("floor price must be reached before the auction ends", "pricing.decrementCents"));
        }

        // Fields of other auction types must stay empty
        PriceConfigChecks.RejectIfSet(config.IncrementCents, "increment", "pricing.incrementCents", Type, errors);
        PriceConfigChecks.RejectIfSet(config.MinimumOfferCents, "minimum offer", "pricing.minimumOfferCents", Type, errors);

        return errors;
    }

    public AuctionError? ValidateOffer(AuctionPriceConfig config, List<Offer> existingOffers, long amountCents, Guid bidderId, DateTimeOffset now, DateTimeOffset startAt, DateTimeOffset endAt)
    {
        if (existingOffers.Count != 0)
            return AuctionError.NotActive();
        long requiredPriceCents = CurrentPriceCents(config, startAt, now);
        if (amountCents != requiredPriceCents)
            return AuctionError.PriceChanged(requiredPriceCents);
        return null;
    }
    public AuctionResult Settle(Guid auctionId, List<Offer> offers, DateTimeOffset now)
    {
        if (offers.Count != 0)
            return AuctionResult.Sold(auctionId, now, offers[0]);
        else
            return AuctionResult.Unsold(auctionId, now);
    }

    // Returns true when the value is present and within range; otherwise adds an error.
    private static bool CheckPrice(long? value, string name, string field, List<AuctionError> errors)
    {
        if (value is null)
        {
            errors.Add(AuctionError.Validation($"{name} is required", field));
            return false;
        }
        if (value <= 0 || value > AuctionLimits.MaxPriceCents)
        {
            errors.Add(AuctionError.Validation($"{name} must be between 1 and {AuctionLimits.MaxPriceCents}", field));
            return false;
        }
        return true;
    }

    public long CurrentPriceCents(AuctionPriceConfig config, DateTimeOffset startAt, DateTimeOffset now)
    {
        long elapsedSeconds = (long)(now - startAt).TotalSeconds;
        if (elapsedSeconds < 0)
            elapsedSeconds = 0;
        long steps = elapsedSeconds / config.StepSeconds!.Value;
        
        long decrement = steps * config.DecrementCents!.Value;
        long currentPrice = config.StartingPriceCents!.Value - decrement;

        return Math.Max(config.FloorPriceCents!.Value, currentPrice);
    }

}