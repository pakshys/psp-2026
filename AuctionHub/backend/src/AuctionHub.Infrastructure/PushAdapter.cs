using AuctionHub.Application.Options;
using WebPush;

namespace AuctionHub.Infrastructure;

public record PushResult(string? Error, TimeSpan? RetryAfter = null);

public class PushAdapter(PushOptions options)
{
    private readonly WebPushClient client = new();
    private readonly VapidDetails vapid =
        new(options.VapidSubject, options.VapidPublicKey, options.VapidPrivateKey);

    public async Task<PushResult> SendAsync(string endpoint, string p256dh, string auth, string payload, CancellationToken ct)
    {
        try
        {
            await client.SendNotificationAsync(new WebPush.PushSubscription(endpoint, p256dh, auth), payload, vapid, ct);
            return new PushResult(null);
        }
        catch (WebPushException ex)
        {
            var header = ex.HttpResponseMessage?.Headers.RetryAfter;
            var retryAfter = header?.Delta ?? (header?.Date - DateTimeOffset.UtcNow);
            return new PushResult($"HTTP_{(int)ex.StatusCode}", retryAfter);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new PushResult(ex.GetType().Name);
        }
    }
}
