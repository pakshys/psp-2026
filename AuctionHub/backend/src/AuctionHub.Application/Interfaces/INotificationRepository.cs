using AuctionHub.Application.Services;
using AuctionHub.Domain.Notifications;

namespace AuctionHub.Application.Interfaces;

public interface INotificationRepository
{
    Task<NotificationList> ListAsync(
        Guid userId,
        bool? unreadOnly,
        int? limit,
        string? cursor,
        CancellationToken ct
    );

    Task<Notification?> MarkReadAsync(Guid id, Guid userId, CancellationToken ct);
    Task<int> UnreadCountAsync(Guid userId, CancellationToken ct);
}
