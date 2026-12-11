namespace AuctionHub.Api;

public record PersonalAuctionList
{
    public string? NextCursor { get; init; }

    public required DateTimeOffset ServerTime { get; init; }

    public required IReadOnlyList<AuctionDetail> Items { get; init; }
}
