namespace AuctionHub.Api.Contracts.Common;

public record ListResponse<T>
{
    public required IReadOnlyList<T> Items { get; init; }
    public string? NextCursor { get; init;}
    public required DateTimeOffset ServerTime { get; init; }
}