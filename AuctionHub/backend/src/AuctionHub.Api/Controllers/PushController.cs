using AuctionHub.Api.Auth;
using AuctionHub.Application.Options;
using AuctionHub.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Route("push")]
public class PushController (PushOptions pushOptions, PushSubscriptionService pushSubscriptions) : ControllerBase
{
    [Authorize, HttpGet("public-key")]
    public ActionResult<PushPublicKeyResponse> GetPublicKey()
    {
        return Ok(new PushPublicKeyResponse
        {
            PublicKey = pushOptions.VapidPublicKey,
            ServerTime = DateTimeOffset.UtcNow
        });
    }

    [Authorize, HttpGet("subscriptions")]
    public async Task<ActionResult<PushSubscriptionList>> ListSubscriptions(CancellationToken ct)
    {
        var subs = await pushSubscriptions.ListAsync(User.UserId(), ct);

        return Ok(new PushSubscriptionList
        {
            Items = subs.Select(s => new PushSubscription
            {
                Id = s.Id,
                DeviceLabel = s.DeviceLabel,
                CreatedAt = s.CreatedAt,
                DisabledAt = s.DisabledAt,
                ServerTime = DateTimeOffset.UtcNow
            }).ToList(),
            NextCursor = null,
            ServerTime = DateTimeOffset.UtcNow
        });
    }

    [Authorize, HttpPost("subscriptions")]
    public async Task<ActionResult<PushSubscriptionCreated>> AddUpdateSubscription(
        CreatePushSubscriptionRequest request, CancellationToken ct)
    {
        var result = await pushSubscriptions.AddOrUpdate(
            User.UserId(),
            new PushSubscriptionInput(request.Endpoint, request.Keys.P256dh, request.Keys.Auth, request.DeviceLabel),
            ct);

        var body = new PushSubscriptionCreated
        {
            Id = result.Subscription.Id,
            DeviceLabel = result.Subscription.DeviceLabel,
            CreatedAt = result.Subscription.CreatedAt,
            ServerTime = result.ServerTime
        };

        return result.Created ? StatusCode(StatusCodes.Status201Created, body) : Ok(body);
    }

    [Authorize, HttpDelete("subscriptions/{id:guid}")]
    public async Task<IActionResult> RemoveSubscription(Guid id, CancellationToken ct)
    {
        await pushSubscriptions.RemoveAsync(User.UserId(), id, ct);
        return NoContent();
    }
}