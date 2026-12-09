// Model, Section 13

public class Auction
{
    public Guid Id { get; set; }
    public Guid SellerId { get; set; }
    public string? Title { get; set; }

    public string? Description { get; set; }
    public AuctionType Type { get; set; }
    public AuctionState State { get; set; }
    public DateTimeOffset? StartAt { get; set; }
    public DateTimeOffset? EndAt { get; set; }
    public long Revision { get; set; }
    public long OfferSequence { get; set; }
    public Guid? HighestOfferId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
    public Guid? CancelledBy { get; set; }
    public string? CancellationReason { get; set; }

    public AuctionPriceConfig PriceConfig { get; set; } = new();
    public AuctionCategory? Category { get; set; }


    public static Auction CreateDraft(Guid sellerId, AuctionType type, DateTimeOffset now)
    {
        Auction draft = new Auction()
        {
            Id =  Guid.NewGuid(),
            Type = type,
            SellerId = sellerId,
            State = AuctionState.DRAFT,
            Revision = 1,
            OfferSequence = 0,
            CreatedAt = now,
            UpdatedAt = now,
        };
        draft.PriceConfig.AuctionId = draft.Id;
        return draft;

    }

}