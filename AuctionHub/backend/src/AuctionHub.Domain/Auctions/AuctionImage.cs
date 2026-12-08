public record AuctionImage(
    Guid Id,
    Guid AuctionId,
    string StorageKey,
    int Position,
    Media MediaType,
    int SizeBytes,
    DateTime CreatedAt
);
