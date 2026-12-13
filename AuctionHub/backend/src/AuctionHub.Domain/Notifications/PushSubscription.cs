// Model, Section 14

namespace AuctionHub.Domain.Notifications;

public class PushSubscription
{
    public required Guid Id { get; init; }
    public required Guid UserId { get; init; }
    public required string Endpoint { get; init; }
    public required string P256dh { get; set; }
    public required string Auth { get; set; }
    public required string DeviceLabel { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? DisabledAt { get; set; }
}