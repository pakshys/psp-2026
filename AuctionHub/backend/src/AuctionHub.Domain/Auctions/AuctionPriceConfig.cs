public record AuctionPriceConfigs(
    Guid AuctionId,
    long? StartingPriceCents,
    long? IncrementCents,
    long? FloorPriceCents,
    long? DecrementCents,
    int? StepSeconds,
    long? MinimumOfferCents
);
