using System.Net;
using AuctionHub.Application.Options;
using WebPush;

namespace AuctionHub.Infrastructure;

public enum PushSendOutcome { Sent, Gone, Failed }

public record PushSendResult(PushSendOutcome Outcome, string? ErrorCode = null);

public class PushAdapter(HttpClient http, PushOptions options)
{
    private readonly WebPushClient client = new(http);
    private readonly VapidDetails vapid =
        new(options.VapidSubject, options.VapidPublicKey, options.VapidPrivateKey);

    public async Task<PushSendResult> SendAsync(
        string endpoint, string p256dh, string auth, string payload, CancellationToken ct)
    {
        try
        {
            var subscription = new WebPush.PushSubscription(endpoint, p256dh, auth);
            await client.SendNotificationAsync(subscription, payload, vapid, ct);
            return new PushSendResult(PushSendOutcome.Sent);
        }
        catch (WebPushException ex) when (ex.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)
        {
            return new PushSendResult(PushSendOutcome.Gone, $"HTTP_{(int)ex.StatusCode}");
        }
        catch (WebPushException ex)
        {
            return new PushSendResult(PushSendOutcome.Failed, $"HTTP_{(int)ex.StatusCode}");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new PushSendResult(PushSendOutcome.Failed, ex.GetType().Name);
        }
    }
}