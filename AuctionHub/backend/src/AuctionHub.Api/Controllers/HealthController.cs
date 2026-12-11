using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Route("health")]
public class HealthController(HealthCheckService healthCheckService) : ControllerBase
{
    [HttpGet("live")]
    public Task<ActionResult<HealthResponse>> Liveness(CancellationToken ct)
    {
        var response = new HealthResponse
        {
            Status = "Healthy",
            ServerTime = DateTimeOffset.UtcNow,
        };

        return Task.FromResult<ActionResult<HealthResponse>>(Ok(response));
    }

    [HttpGet("ready")]
    public async Task<ActionResult<HealthResponse>> Readiness(CancellationToken ct)
    {
        HealthReport report = await healthCheckService.CheckHealthAsync(ct);

        var response = new HealthResponse
        {
            Status = report.Status.ToString(),
            ServerTime = DateTimeOffset.UtcNow,
        };

        var isHealthy = report.Status == HealthStatus.Healthy;
        return isHealthy ? Ok(response) : StatusCode(503, response);
    }
}
