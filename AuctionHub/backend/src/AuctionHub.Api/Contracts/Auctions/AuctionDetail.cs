using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AuctionHub.Api;

[JsonConverter(typeof(JsonStringEnumConverter<AuctionType>))]
public enum AuctionType
{
    ASCENDING,
    DESCENDING,
    SEALED
}

[JsonConverter(typeof(JsonStringEnumConverter<AuctionState>))]
public enum AuctionState
{
    DRAFT,
    SCHEDULED,
    ACTIVE,
    FINALIZING,
    ENDED,
    CANCELLED
}

[JsonConverter(typeof(JsonStringEnumConverter<AuctionOutcome>))]
public enum AuctionOutcome
{
    SOLD,
    UNSOLD
}

public record AuctionPricing
{
    [Range(typeof(long), "1", "100000000")]
    public long? StartingPriceCents { get; init; }

    [Range(typeof(long), "1", "100000000")]
    public long? IncrementCents { get; init; }

    [Range(typeof(long), "1", "100000000")]
    public long? FloorPriceCents { get; init; }

    [Range(typeof(long), "1", "100000000")]
    public long? DecrementCents { get; init; }

    [Range(1, int.MaxValue)]
    public int? StepSeconds { get; init; }

    [Range(typeof(long), "1", "100000000")]
    public long? MinimumOfferCents { get; init; }
}

public record SellerSummary
{
    public required Guid Id { get; init; }

    public required string DisplayName { get; init; }
}

public record Image
{
    public required Guid Id { get; init; }

    [Required]
    [Url]
    public required string Url { get; init; }

    [Range(0, int.MaxValue)]
    public required int Position { get; init; }
}

public record AuctionResult
{
    [Required]
    public required AuctionOutcome Outcome { get; init; }

    [Range(typeof(long), "1", "100000000")]
    public long? WinningAmountCents { get; init; }

    public required DateTimeOffset SettledAt { get; init; }
}

public record AuctionDetail
{
    public required Guid Id { get; init; }

    public required SellerSummary Seller { get; init; }

    public string? Title { get; init; }

    public string? Description { get; init; }

    public string? Category { get; init; }

    public required AuctionType Type { get; init; }

    public required AuctionState State { get; init; }

    public required long Revision { get; init; }

    public DateTimeOffset? StartAt { get; init; }

    public DateTimeOffset? EndAt { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public AuctionPricing? Pricing { get; init; }

    public long? CurrentPriceCents { get; init; }

    public long? MinimumBidCents { get; init; }

    public DateTimeOffset? NextPriceChangeAt { get; init; }

    public required IReadOnlyList<Image> Images { get; init; }

    public required bool IsWatching { get; init; }

    public string? CancellationReason { get; init; }

    public AuctionResult? Result { get; init; }

    public required DateTimeOffset ServerTime { get; init; }
}

public record PublicAuctionDetail
{
    public required Guid Id { get; init; }

    public required SellerSummary Seller { get; init; }

    public string? Title { get; init; }

    public string? Category { get; init; }

    public required AuctionType Type { get; init; }

    public required AuctionState State { get; init; }

    public required long Revision { get; init; }

    public DateTimeOffset? StartAt { get; init; }

    public DateTimeOffset? EndAt { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public long? CurrentPriceCents { get; init; }

    public long? MinimumBidCents { get; init; }

    public DateTimeOffset? NextPriceChangeAt { get; init; }

    public required IReadOnlyList<Image> Images { get; init; }

    public required bool IsWatching { get; init; }

    public required DateTimeOffset ServerTime { get; init; }
}
