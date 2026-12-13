using System.Text.Json;
using AuctionHub.Infrastructure;
using Dapper;
using Npgsql;

namespace AuctionHub.Worker.Workers;

public class PushDeliveryWorker(NpgsqlDataSource db, PushAdapter push, ILogger<PushDeliveryWorker> logger)
    : BackgroundService
{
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

        var deliveries = await connection.QueryAsync<DeliveryRow>(
            """
            SELECT d.id, d.subscription_id, d.notification_id, n.auction_id, n.title,
                   s.endpoint, s.p256dh, s.auth
            FROM push_deliveries d
            JOIN notifications n      ON n.id = d.notification_id
            JOIN push_subscriptions s ON s.id = d.subscription_id
            WHERE d.state = 'PENDING' AND s.disabled_at IS NULL
            """);

        foreach (var d in deliveries)
        {
            var payload = JsonSerializer.Serialize(new
            {
                notificationId = d.NotificationId,
                title = d.Title,
                url = $"/pages/auction.html?id={d.AuctionId}"
            });

            var error = await push.SendAsync(d.Endpoint, d.P256dh, d.Auth, payload, token);

            await connection.ExecuteAsync(
                """
                UPDATE push_deliveries
                SET state = @State::push_delivery_state, attempts = attempts + 1, last_error_code = @Error
                WHERE id = @Id
                """,
                new { d.Id, State = error is null ? "SENT" : "FAILED", Error = error });

            if (error is "HTTP_404" or "HTTP_410")
            {
                await connection.ExecuteAsync(
                    "UPDATE push_subscriptions SET disabled_at = now() WHERE id = @SubscriptionId",
                    new { d.SubscriptionId });
            }
        }
    }

    private record DeliveryRow(
        Guid Id, Guid SubscriptionId, Guid NotificationId, Guid AuctionId, string Title,
        string Endpoint, string P256dh, string Auth);
}