// Section 8.1, 8.2

using AuctionHub.Application.Interfaces;
using AuctionHub.Domain.Notifications;

namespace AuctionHub.Application.Services;

public class NotificationService(IUnitOfWork uow, INotificationRepository notifications, IEventStreamService eventStream)
{
    public async Task<NotificationList> ListAsync(
        Guid userId,
        bool? unreadOnly,
        int? limit,
        string? cursor,
        CancellationToken ct
    )
    {
        await uow.BeginAsync(ct);
        var list = await notifications.ListAsync(userId, unreadOnly, limit, cursor, ct);
        await uow.CommitAsync(ct);

        return list;
    }

    public async Task<Notification?> MarkReadAsync(Guid id, Guid userId, CancellationToken ct)
    {
        await uow.BeginAsync(ct);
        var notification = await notifications.MarkReadAsync(id, userId, ct);
        await uow.CommitAsync(ct);

        eventStream.PublishInboxUpdated(userId, "READ");

        return notification;
    }

    public async Task<UnreadCount> UnreadCountAsync(Guid userId, CancellationToken ct)
    {
        await uow.BeginAsync(ct);

        var now = await uow.GetDbTimeAsync(ct);
        var count = await notifications.UnreadCountAsync(userId, ct);

        await uow.CommitAsync(ct);

        return new(count, now);
    }
}

public record NotificationList(
    IReadOnlyList<Notification> Items,
    string? NextCursor,
    DateTimeOffset ServerTime
);

public record UnreadCount(int Count, DateTimeOffset ServerTime);
