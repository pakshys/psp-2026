// Model, Section 14

namespace AuctionHub.Domain.Notifications;

public class Notification
{
    public required Guid Id;
    public required NotificationType Type;
    public required Guid AuctionId;
    public required string Title;
    public required string Body;
    public required DateTimeOffset CreatedAt;
    public DateTimeOffset? ReadAt;
}
