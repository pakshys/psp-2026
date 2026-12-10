using System.ComponentModel.DataAnnotations;

namespace AuctionHub.Api;

public record HealthResponse
{
    [Required]
    public required string Status { get; init; }

    public required DateTimeOffset ServerTime { get; init; }
}
