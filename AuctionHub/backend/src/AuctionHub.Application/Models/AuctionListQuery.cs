namespace AuctionHub.Application.Models;

public sealed record AuctionListQuery(
    string? Q,
    AuctionCategory? Category,
    AuctionType? Type,
    string[] States,
    DateTimeOffset? AfterCreatedAt,
    Guid? AfterId,
    int Take);

public sealed record AuctionPage(IReadOnlyList<AuctionView> Items, string? NextCursor, DateTimeOffset ServerTime);