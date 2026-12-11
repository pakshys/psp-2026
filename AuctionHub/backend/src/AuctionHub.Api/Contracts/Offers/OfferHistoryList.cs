using System.ComponentModel.DataAnnotations;

namespace AuctionHub.Api.Contracts.Offers;

public record PublicOffer
{
    public required Guid Id { get; init; }

    [Range(typeof(long), "1", "100000000")]
    public required long AmountCents { get; init; }

    public required long Sequence { get; init; }

    public required DateTimeOffset AcceptedAt { get; init; }
}

public record OfferHistoryList
{
    public string? NextCursor { get; init; }

    public required DateTimeOffset ServerTime { get; init; }

    public required IReadOnlyList<PublicOffer> Items { get; init; }
}
