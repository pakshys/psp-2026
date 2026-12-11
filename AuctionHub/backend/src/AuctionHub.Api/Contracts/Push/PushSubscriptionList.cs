namespace AuctionHub.Api;

public record PushSubscription : PushSubscriptionCreated
{
    public DateTimeOffset? DisabledAt { get; init; }
}

public record PushSubscriptionList
{
    public string? NextCursor { get; init; }

    public required DateTimeOffset ServerTime { get; init; }

    public required IReadOnlyList<PushSubscription> Items { get; init; }
}
