public record AuctionResult(
    Guid AuctionId,
    AuctionOutcome Outcome,
    Guid? WinningOfferId,
    Guid? WinnerId,
    long? WinningAmountCents,
    DateTime? SettledAt
);
