using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Authorize]
[Route("sessions")]
public class SessionsController(IIdentityService identity) : ControllerBase
{
    [HttpGet]
    public Task<ActionResult<IReadOnlyList<SessionResponse>>> ListSessions(CancellationToken ct)
        {
            throw new NotImplementedException();
        }

    [HttpDelete("{id:guid}")]
    public Task<IActionResult> RevokeSession(Guid id, CancellationToken ct)
        {
            throw new NotImplementedException();
        }
}

public record SessionList;
public record SessionDto;