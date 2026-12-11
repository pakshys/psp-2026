namespace AuctionHub.Api.Contracts.Notifications;

public record NotificationList
{
    public string? NextCursor { get; init; }

    public required DateTimeOffset ServerTime { get; init; }

    public required IReadOnlyList<Notification> Items { get; init; }
}
