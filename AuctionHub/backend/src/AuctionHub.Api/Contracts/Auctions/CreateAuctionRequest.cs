using System.ComponentModel.DataAnnotations;

namespace AuctionHub.Api;

public record CreateAuctionRequest
{
    public string? Title { get; init; }

    public string? Description { get; init; }

    public string? Category { get; init; }

    [Required]
    public required AuctionType Type { get; init; }

    public DateTimeOffset? StartAt { get; init; }

    public DateTimeOffset? EndAt { get; init; }

    public AuctionPricing? Pricing { get; init; }
}
