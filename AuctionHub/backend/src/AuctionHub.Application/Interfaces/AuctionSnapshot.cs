namespace AuctionHub.Application.Interfaces;

public sealed record LegacyAuctionSnapshot(
    Guid Id,
    Guid SellerId,
    AuctionType Type,
    AuctionState State,
    DateTimeOffset? StartAt,
    DateTimeOffset? EndAt,
    long Revision,
    long OfferSequence);