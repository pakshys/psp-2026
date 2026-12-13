namespace AuctionHub.Application.Models;

public sealed record AuctionListQuery(
    string? Q,
    AuctionCategory? Category,
    AuctionType? Type,
    string[] States,
    DateTimeOffset? AfterCreatedAt,
    Guid? AfterId,
    int Take,
    string? Scope = null,
    Guid? UserId = null);

public sealed record AuctionPage(IReadOnlyList<AuctionView> Items, string? NextCursor, DateTimeOffset ServerTime);