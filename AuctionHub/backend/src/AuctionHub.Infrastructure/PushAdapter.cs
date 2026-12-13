using AuctionHub.Application.Options;
using WebPush;

namespace AuctionHub.Infrastructure;

public class PushAdapter(PushOptions options)
{
    private readonly WebPushClient client = new();
    private readonly VapidDetails vapid =
        new(options.VapidSubject, options.VapidPublicKey, options.VapidPrivateKey);

    public async Task<string?> SendAsync(string endpoint, string p256dh, string auth, string payload, CancellationToken ct)
    {
        try
        {
            await client.SendNotificationAsync(new WebPush.PushSubscription(endpoint, p256dh, auth), payload, vapid, ct);
            return null;
        }
        catch (WebPushException ex)
        {
            return $"HTTP_{(int)ex.StatusCode}";
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return ex.GetType().Name;
        }
    }
}