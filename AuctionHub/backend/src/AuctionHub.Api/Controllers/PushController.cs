using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Route("push")]
public class PushController (IIdentityService identity) : ControllerBase
{
    [Authorize, HttpGet("public-key")]
    public Task<ActionResult<PushPublicKeyResponse>> GetPublicKey(CancellationToken ct)
    {
        throw new NotImplementedException();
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