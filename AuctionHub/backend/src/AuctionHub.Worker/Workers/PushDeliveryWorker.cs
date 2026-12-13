using System.Text.Json;
using AuctionHub.Infrastructure;
using Dapper;
using Npgsql;

namespace AuctionHub.Worker.Workers;

public class PushDeliveryWorker(NpgsqlDataSource db, PushAdapter push, ILogger<PushDeliveryWorker> logger)
    : BackgroundService
{
    private static readonly TimeSpan[] RetryDelays =
    [
        TimeSpan.FromSeconds(5),
        TimeSpan.FromSeconds(30),
        TimeSpan.FromMinutes(2),
        TimeSpan.FromMinutes(10)
    ];

    protected override async Task ExecuteAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                await SendPendingAsync(token);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "PushDeliveryWorker failed");
            }

            await Task.Delay(1000, token);
        }
    }

    private async Task SendPendingAsync(CancellationToken token)
    {
        await using var connection = await db.OpenConnectionAsync(token);

        await connection.ExecuteAsync(
            """
            UPDATE push_deliveries d
            SET state = 'FAILED',
                last_error_code = CASE WHEN d.expires_at <= now() THEN 'EXPIRED' ELSE 'SUBSCRIPTION_DISABLED' END
            FROM push_subscriptions s
            WHERE s.id = d.subscription_id
              AND d.state = 'PENDING'
              AND (d.expires_at <= now() OR s.disabled_at IS NOT NULL)
            """);

        var deliveries = await connection.QueryAsync<DeliveryRow>(
            """
            SELECT d.id, d.subscription_id, d.notification_id, d.attempts, n.auction_id, n.title,
                   s.endpoint, s.p256dh, s.auth
            FROM push_deliveries d
            JOIN notifications n      ON n.id = d.notification_id
            JOIN push_subscriptions s ON s.id = d.subscription_id
            WHERE d.state = 'PENDING' AND d.next_attempt_at <= now()
            """);

        foreach (var d in deliveries)
        {
            var payload = JsonSerializer.Serialize(new
            {
                notificationId = d.NotificationId,
                title = d.Title,
                url = $"/pages/auction.html?id={d.AuctionId}"
            });

            var result = await push.SendAsync(d.Endpoint, d.P256dh, d.Auth, payload, token);

            var attempt = d.Attempts + 1;
            var gone = result.Error is "HTTP_404" or "HTTP_410";

            string state;
            var retryIn = TimeSpan.Zero;

            if (result.Error is null)
                state = "SENT";
            else if (gone || attempt > RetryDelays.Length)
                state = "FAILED";
            else
            {
                state = "PENDING";
                retryIn = result.RetryAfter ?? RetryDelays[attempt - 1];
            }

            await connection.ExecuteAsync(
                """
                UPDATE push_deliveries
                SET state = @State::push_delivery_state,
                    attempts = @Attempt,
                    last_error_code = @Error,
                    next_attempt_at = now() + @RetrySeconds * interval '1 second'
                WHERE id = @Id
                """,
                new { d.Id, State = state, Attempt = attempt, result.Error, RetrySeconds = retryIn.TotalSeconds });

            if (gone)
            {
                await connection.ExecuteAsync(
                    "UPDATE push_subscriptions SET disabled_at = now() WHERE id = @SubscriptionId",
                    new { d.SubscriptionId });
            }
        }
    }

    private record DeliveryRow(
        Guid Id, Guid SubscriptionId, Guid NotificationId, int Attempts, Guid AuctionId, string Title,
        string Endpoint, string P256dh, string Auth);
}
