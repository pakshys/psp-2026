namespace AuctionHub.Api;

public record PublicAuctionList
{
    public string? NextCursor { get; init; }

    public required DateTimeOffset ServerTime { get; init; }

    public required IReadOnlyList<PublicAuctionDetail> Items { get; init; }
}
