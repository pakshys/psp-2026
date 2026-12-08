public record Offer(
    Guid Id,
    Guid AuctionId,
    Guid BidderId,
    OfferKind Kind,
    long AmountCents,
    long Sequence,
    DateTime AcceptedAt
);
