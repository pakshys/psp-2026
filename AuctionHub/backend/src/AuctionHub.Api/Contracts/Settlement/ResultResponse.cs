namespace AuctionHub.Api;

public record ResultResponse
{
    public AuctionResult? Result { get; init; }

    public required DateTimeOffset ServerTime { get; init; }
}
