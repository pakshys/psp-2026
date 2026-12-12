using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AuctionHub.Application.Services;
using AuctionHub.Api.Auth;
using AuctionHub.Api.Contracts.Common;
using AuctionHub.Api.Contracts.Sessions;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Authorize]
[Route("sessions")]
public class SessionsController(IdentityService identity) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var sessions = await identity.ListActiveSessionsAsync(User.UserId());
        var current = User.SessionId();
        return Ok(new ListResponse<SessionDto>
        {
            Items = sessions.Select(s => SessionDto.From(s, current)).ToList(),
            NextCursor = null,
            ServerTime = DateTimeOffset.UtcNow
        });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Revoke(Guid id, CancellationToken ct)
    {
        await identity.RevokeSessionAsync(User.UserId(), id);
        return NoContent();
    }
}