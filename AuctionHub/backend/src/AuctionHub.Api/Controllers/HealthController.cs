using Microsoft.AspNetCore.Mvc;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Route("health")]
public class HealthController : ControllerBase
{
    [HttpGet("live")]
    public Task<ActionResult<HealthResponse>> Liveness(CancellationToken ct)
    {
        throw new NotImplementedException();
    }

    [HttpGet("ready")]
    public Task<ActionResult<HealthResponse>> Readiness(CancellationToken ct)
    {
        throw new NotImplementedException();
    }
}
