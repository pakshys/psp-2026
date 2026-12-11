using System.ComponentModel.DataAnnotations;

namespace AuctionHub.Api;

public record UnreadCountResponse
{
    [Range(0, int.MaxValue)]
    public required int Count { get; init; }

    public required DateTimeOffset ServerTime { get; init; }
}
