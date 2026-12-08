// Model, Section 14
public class Offer
{
    public Guid Id { get; set; }
    public Guid AuctionId { get; set; }
    public Guid BidderId { get; set; }
    public OfferKind Kind { get; set; }
    public long AmountCents { get; set; }
    public long Sequence { get; set; }
    public DateTimeOffset AcceptedAt { get; set; }
}
