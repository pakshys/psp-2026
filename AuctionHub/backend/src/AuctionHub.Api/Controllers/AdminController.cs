
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Route("admin")]
[Authorize(Roles = "Admin")]
public class AdminController(IIdentityService identity) : ControllerBase
{
    [HttpGet("users")]
    public Task<ActionResult<AdminUserList>> ListUsers(
        [FromQuery] string? q,
        [FromQuery] bool? blocked,
        [FromQuery] int? limit,
        [FromQuery] string? cursor,
        CancellationToken ct
        )
    {
        throw new NotImplementedException();
    }

    [HttpPut("users/{id:guid}/block")]
    public Task<ActionResult<AdminUser>> BlockUser(Guid id, ReasonRequest request,CancellationToken ct)
    {
        throw new NotImplementedException();
    }

    [HttpDelete("users/{id:guid}/block")]
    public Task<ActionResult<AdminUser>> UnblockUser(Guid id, CancellationToken ct)
    {
        throw new NotImplementedException();
    }

    [HttpGet("audit")]
    public Task<ActionResult<AuditList>> ListAuditRecords(
        [FromQuery] Guid? auctionId,
        [FromQuery] Guid? userId,
        [FromQuery] int? limit,
        [FromQuery] string? cursor,
        CancellationToken ct
        )
    {
        throw new NotImplementedException();
    }
}
