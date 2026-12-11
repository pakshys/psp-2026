using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AuctionHub.Api.Contracts.Offers;

[JsonConverter(typeof(JsonStringEnumConverter<OfferKindDto>))]
public enum OfferKindDto
{
    BID,
    SEALED_OFFER
}

public record OfferDto
{
    public required Guid Id { get; init; }

    public required Guid AuctionId { get; init; }

    public required OfferKindDto Kind { get; init; }

    [Range(typeof(long), "1", "100000000")]
    public required long AmountCents { get; init; }

    public required long Sequence { get; init; }

    public required DateTimeOffset AcceptedAt { get; init; }
}

public record AcceptedOfferResponse
{
    public required OfferDto Offer { get; init; }

    public required long Revision { get; init; }

    public required DateTimeOffset ServerTime { get; init; }
}
