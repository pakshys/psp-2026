namespace AuctionHub.Api;

public record UpdateAuctionRequest
{
    public string? Title { get; init; }

    public string? Description { get; init; }

    public string? Category { get; init; }

    public DateTimeOffset? StartAt { get; init; }

    public DateTimeOffset? EndAt { get; init; }

    public AuctionPricing? Pricing { get; init; }
}
