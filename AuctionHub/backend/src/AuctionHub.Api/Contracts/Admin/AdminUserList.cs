namespace AuctionHub.Api;

public record AdminUserList
{
    public string? NextCursor { get; init; }

    public required DateTimeOffset ServerTime { get; init; }

    public required IReadOnlyList<AdminUser> Items { get; init; }
}
