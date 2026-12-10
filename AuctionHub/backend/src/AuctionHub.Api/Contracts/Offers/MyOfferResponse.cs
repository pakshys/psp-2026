namespace AuctionHub.Api;

public record MyOfferResponse
{
    public Offer? Offer { get; init; }

    public required DateTimeOffset ServerTime { get; init; }
}
