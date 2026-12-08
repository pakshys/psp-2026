public record Notification(
    Guid Id,
    Guid RecipientId,
    Guid EventId,
    Guid AuctionId,
    NotificationType Type,
    string Title,
    string Body,
    DateTime CreatedAt,
    DateTime? ReadAt
);
