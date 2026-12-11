using System.ComponentModel.DataAnnotations;

namespace AuctionHub.Api;

public record ContactResponse
{
    public required string DisplayName { get; init; }

    public required string Email { get; init; }

    public required DateTimeOffset ServerTime { get; init; }
}
