using AuctionHub.Application.Options;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Route("push")]
public class PushController (PushOptions pushOptions) : ControllerBase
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
    public Task<ActionResult<PushSubscriptionList>> ListSubscriptions(CancellationToken ct)
    {
        throw new NotImplementedException();
    }

    [Authorize, HttpPost("subscriptions")]
    public Task<ActionResult<PushSubscriptionCreated>> AddUpdateSubscription(CreatePushSubscriptionRequest request, CancellationToken ct)
    {
        throw new NotImplementedException();
    }

    [Authorize, HttpDelete("subscriptions/{id:guid}")]
    public Task<IActionResult> RemoveSubscription(Guid id, CancellationToken ct)
    {
        throw new NotImplementedException();
    }
}