using System.ComponentModel.DataAnnotations;

namespace AuctionHub.Api;

public record PublicOffer
{
    public required Guid Id { get; init; }

    [Range(0, int.MaxValue)]
    public required int AmountCents { get; init; }

    public required int Sequence { get; init; }

    public required DateTimeOffset AcceptedAt { get; init; }
}

public record OfferHistoryList
{
    public string? NextCursor { get; init; }

    public required DateTimeOffset ServerTime { get; init; }

    public required IReadOnlyList<PublicOffer> Items { get; init; }
}
