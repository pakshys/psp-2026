using DomainOffer = global::Offer;
using DomainOfferKind = global::OfferKind;

namespace AuctionHub.Api.Contracts.Offers;

public static class OfferMapper
{
    public static OfferDto ToDto(DomainOffer offer) => new()
    {
        Id = offer.Id,
        AuctionId = offer.AuctionId,
        Kind = offer.Kind switch
        {
            DomainOfferKind.BID => OfferKindDto.BID,
            DomainOfferKind.PURCHASE => OfferKindDto.BID,
            DomainOfferKind.SEALED => OfferKindDto.SEALED_OFFER,
            _ => throw new InvalidOperationException($"Offer kind {offer.Kind} is not public.")
        },
        AmountCents = offer.AmountCents,
        Sequence = offer.Sequence,
        AcceptedAt = offer.AcceptedAt
    };
}
