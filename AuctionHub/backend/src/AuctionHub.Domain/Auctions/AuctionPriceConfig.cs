// Model, Section 13

public class AuctionPriceConfig
{
    public Guid AuctionId { get; set; }

    public long? StartingPriceCents { get; set; }
    public long? IncrementCents { get; set; }

    public long? FloorPriceCents { get; set; }
    public long? DecrementCents { get; set; }

    public int? StepSeconds { get; set; }
    public long? MinimumOfferCents { get; set; } 

}