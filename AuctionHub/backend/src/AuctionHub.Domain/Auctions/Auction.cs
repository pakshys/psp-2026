// Model, Section 13
public class Auction
{
    public Guid Id { get; set; }
    public string Title { get; set; }

    public string Description { get; set; }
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
    public Guid? CanceledBy { get; set; }
    public string? CancelationReason { get; set; }
    

}