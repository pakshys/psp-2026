using AuctionHub.Application.Interfaces;
using AuctionHub.Domain.Notifications;
using AuctionHub.Infrastructure.Persistence;
using Dapper;

namespace AuctionHub.Infrastructure.Repositories;

public class PushSubscriptionRepository(UnitOfWork uow) : IPushSubscriptionRepository
{
    // Returns false if there already exists this PushSubscription
    public async Task<bool> TryInsertAsync(PushSubscription s, CancellationToken ct)
    {
        var rows = await uow.Connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO push_subscriptions
                (id, user_id, endpoint, p256dh, auth, device_label, created_at, disabled_at)
            VALUES
                (@Id, @UserId, @Endpoint, @P256dh, @Auth, @DeviceLabel, @CreatedAt, NULL)
            ON CONFLICT (endpoint) DO NOTHING
            """,
            s, uow.Transaction, cancellationToken: ct));

        return rows == 1;
    }

    public async Task<PushSubscription> GetByEndpointForUpdateAsync(string endpoint, CancellationToken ct)
    {
        return await uow.Connection.QuerySingleAsync<PushSubscription>(new CommandDefinition(
            """
            SELECT *
            FROM push_subscriptions
            WHERE endpoint = @endpoint
            FOR UPDATE
            """,
            new { endpoint }, uow.Transaction, cancellationToken: ct));
    }

    public async Task UpdateKeysAsync(Guid id, string p256dh, string auth, CancellationToken ct)
    {
        await uow.Connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE push_subscriptions
            SET p256dh = @p256dh, auth = @auth, disabled_at = NULL
            WHERE id = @id
            """,
            new { id, p256dh, auth }, uow.Transaction, cancellationToken: ct));
    }

    public async Task<List<PushSubscription>> ListByUserAsync(Guid userId, CancellationToken ct)
    {
        var rows = await uow.Connection.QueryAsync<PushSubscription>(new CommandDefinition(
            """
            SELECT *
            FROM push_subscriptions
            WHERE user_id = @userId
            ORDER BY created_at DESC, id DESC
            """,
            new { userId }, uow.Transaction, cancellationToken: ct));

        return rows.ToList();
    }

    public async Task<PushSubscription?> GetByIdForUpdateAsync(Guid id, CancellationToken ct)
    {
        return await uow.Connection.QuerySingleOrDefaultAsync<PushSubscription>(new CommandDefinition(
            """
            SELECT *
            FROM push_subscriptions
            WHERE id = @id
            FOR UPDATE
            """,
            new { id }, uow.Transaction, cancellationToken: ct));
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        await uow.Connection.ExecuteAsync(new CommandDefinition(
            """
            DELETE FROM push_deliveries WHERE subscription_id = @id;
            DELETE FROM push_subscriptions WHERE id = @id;
            """,
            new { id }, uow.Transaction, cancellationToken: ct));
    }

    public async Task DeleteAllByUserAsync(Guid userId, CancellationToken ct)
    {
        await uow.Connection.ExecuteAsync(
            new CommandDefinition(
                """
                DELETE FROM push_deliveries
                WHERE subscription_id IN (
                    SELECT id FROM push_subscriptions WHERE user_id = @userId
                );
                DELETE FROM push_subscriptions WHERE user_id = @userId;
                """,
                new { userId },
                uow.Transaction,
                cancellationToken: ct
            )
        );
    }
}
