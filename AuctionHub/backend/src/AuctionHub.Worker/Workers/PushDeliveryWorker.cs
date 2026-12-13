using System.Text.Json;
using AuctionHub.Infrastructure;
using Dapper;
using Npgsql;

namespace AuctionHub.Worker.Workers;

public class PushDeliveryWorker(NpgsqlDataSource db, PushAdapter push, ILogger<PushDeliveryWorker> logger)
    : BackgroundService
{
    private const int BatchSize = 20;

    protected override async Task ExecuteAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            var handled = 0;
            try
            {
                handled = await ProcessBatchAsync(token);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "PushDeliveryWorker loop failed");
            }

            if (handled == 0)
                await Task.Delay(1000, token);
        }
    }

    private async Task<int> ProcessBatchAsync(CancellationToken token)
    {
        await using var connection = await db.OpenConnectionAsync(token);
        await using var transaction = await connection.BeginTransactionAsync(token);

        var deliveries = (await connection.QueryAsync<DeliveryRow>(new CommandDefinition(
            """
            SELECT d.id, d.notification_id, d.subscription_id,
                   n.auction_id, n.title,
                   s.endpoint, s.p256dh, s.auth
            FROM push_deliveries d
            JOIN notifications n      ON n.id = d.notification_id
            JOIN push_subscriptions s ON s.id = d.subscription_id
            WHERE d.state = 'PENDING'
              AND d.next_attempt_at <= clock_timestamp()
              AND d.expires_at > clock_timestamp()
              AND s.disabled_at IS NULL
            ORDER BY d.next_attempt_at
            LIMIT @BatchSize
            FOR UPDATE OF d SKIP LOCKED
            """,
            new { BatchSize }, transaction, cancellationToken: token))).ToList();

        foreach (var d in deliveries)
        {
            // §8.2: notification ID, generic title, app-relative auction URL. No body (it contains the item title).
            var payload = JsonSerializer.Serialize(new
            {
                notificationId = d.NotificationId,
                title = d.Title,
                url = $"/pages/auction.html?id={d.AuctionId}"
            });

            var result = await push.SendAsync(d.Endpoint, d.P256dh, d.Auth, payload, token);

            if (result.Outcome == PushSendOutcome.Sent)
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    UPDATE push_deliveries
                    SET state = 'SENT', attempts = attempts + 1, last_error_code = NULL
                    WHERE id = @Id
                    """,
                    new { d.Id }, transaction, cancellationToken: token));
                continue;
            }

            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE push_deliveries
                SET state = 'FAILED', attempts = attempts + 1, last_error_code = @Code
                WHERE id = @Id
                """,
                new { d.Id, Code = result.ErrorCode }, transaction, cancellationToken: token));

            if (result.Outcome == PushSendOutcome.Gone)
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    UPDATE push_subscriptions
                    SET disabled_at = clock_timestamp()
                    WHERE id = @SubscriptionId AND disabled_at IS NULL
                    """,
                    new { d.SubscriptionId }, transaction, cancellationToken: token));
            }

            logger.LogWarning("Push delivery {DeliveryId} failed: {ErrorCode}", d.Id, result.ErrorCode);
        }

        await transaction.CommitAsync(token);
        return deliveries.Count;
    }

    private record DeliveryRow(
        Guid Id, Guid NotificationId, Guid SubscriptionId,
        Guid AuctionId, string Title,
        string Endpoint, string P256dh, string Auth);
}