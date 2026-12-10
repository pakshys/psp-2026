using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AuctionHub.Api;

[JsonConverter(typeof(JsonStringEnumConverter<OfferKind>))]
public enum OfferKind
{
    BID,
    SEALED_OFFER
}

public record Offer
{
    public required Guid Id { get; init; }

    public required Guid AuctionId { get; init; }

    public required OfferKind Kind { get; init; }

    [Range(0, int.MaxValue)]
    public required int AmountCents { get; init; }

    public required int Sequence { get; init; }

    public required DateTimeOffset AcceptedAt { get; init; }
}

public record AcceptedOfferResponse
{
    public required Offer Offer { get; init; }

    public required int Revision { get; init; }

    public required DateTimeOffset ServerTime { get; init; }
}
