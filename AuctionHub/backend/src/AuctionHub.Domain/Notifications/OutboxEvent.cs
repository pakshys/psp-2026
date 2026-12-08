public record OutboxEvent(
    Guid Id,
    Guid AuctionId,
    OutboxKind Kind,
    string Payload,
    DateTime OccurredAt,
    DateTime? ProcessedAt,
    int Attempts,
    DateTime NextAttemptAt,
    DateTime? LeaseUntil,
    string? RecipientCursor
);
