namespace AuctionHub.Api;

public record PurchaseResponse
{
    public required Offer Offer { get; init; }

    public required long Revision { get; init; }

    public required DateTimeOffset ServerTime { get; init; }

    public required AuctionResult Result { get; init; }
}
