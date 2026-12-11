namespace AuctionHub.Application.Models;

public sealed record AuctionSnapshot(
    Guid Id,
    Guid SellerId,
    AuctionType Type,
    AuctionState State,
    DateTimeOffset? StartAt,
    DateTimeOffset? EndAt,
    long Revision,
    long OfferSequence)
{
    public AuctionSnapshot()
        : this(Guid.Empty, Guid.Empty, default, default, null, null, 0, 0)
    {
    }
}
