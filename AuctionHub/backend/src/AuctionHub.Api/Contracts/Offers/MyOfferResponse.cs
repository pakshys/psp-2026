namespace AuctionHub.Api.Contracts.Offers;

public record MyOfferResponse
{
    public OfferDto? Offer { get; init; }

    public required DateTimeOffset ServerTime { get; init; }
}
