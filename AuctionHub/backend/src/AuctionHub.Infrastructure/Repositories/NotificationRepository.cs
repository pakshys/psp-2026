using System.Transactions;
using AuctionHub.Application.Interfaces;
using AuctionHub.Application.Services;
using AuctionHub.Domain.Notifications;
using AuctionHub.Infrastructure.Persistence;
using Dapper;

namespace AuctionHub.Infrastructure.Repositories;

public class NotificationRepository(UnitOfWork uow) : INotificationRepository
{
    public async Task<NotificationList> ListAsync(
        Guid userId,
        bool? unreadOnly,
        int? limit,
        string? cursor,
        CancellationToken ct
    )
    {
        var clampedLimit = Math.Clamp(limit ?? 20, 1, 100);

        var notifications = await uow.Connection.QueryAsync<Notification>(
            new CommandDefinition(
                """
                SELECT *
                FROM notifications
                WHERE recipient_id = @userId AND
                      (@unreadOnly IS NULL OR @unreadOnly = FALSE OR read_at IS NULL) AND
                      (@cursor IS NOT NULL OR TRUE)
                ORDER BY created_at DESC,
                         id DESC
                LIMIT @clampedLimit
                """,
                new
                {
                    userId,
                    unreadOnly,
                    cursor,
                    clampedLimit,
                },
                transaction: uow.Transaction,
                cancellationToken: ct
            )
        );

        return new NotificationList(
            (IReadOnlyList<Notification>)notifications,
            default,
            await uow.GetDbTimeAsync(ct)
        );
    }

    public async Task<Notification?> MarkReadAsync(Guid id, Guid userId, CancellationToken ct)
    {
        await uow.Connection.ExecuteAsync(
            new CommandDefinition(
                """
                UPDATE notifications
                SET read_at = COALESCE(read_at, now())
                WHERE id = @id AND
                      recipient_id = @userId
                """,
                new { id, userId },
                transaction: uow.Transaction,
                cancellationToken: ct
            )
        );

        return await uow.Connection.QuerySingleOrDefaultAsync<Notification>(
            new CommandDefinition(
                """
                SELECT *
                FROM notifications
                WHERE id = @id AND
                      recipient_id = @userId
                """,
                new { id, userId },
                transaction: uow.Transaction,
                cancellationToken: ct
            )
        );
    }

    public Task<int> UnreadCountAsync(Guid userId, CancellationToken ct) =>
        uow.Connection.QuerySingleAsync<int>(
            new CommandDefinition(
                """
                SELECT count(*)
                FROM notifications
                WHERE recipient_id = @userId AND
                      read_at IS NULL
                """,
                new { userId },
                transaction: uow.Transaction,
                cancellationToken: ct
            )
        );
}
