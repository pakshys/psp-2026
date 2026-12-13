using AuctionHub.Api.Auth;
using AuctionHub.Api.Contracts.Admin;
using AuctionHub.Api.Contracts.Common;
using AuctionHub.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Route("admin")]
[Authorize(Roles = "ADMIN")]
public class AdminController(ModerationService moderation) : ControllerBase
{
    [HttpGet("users")]
    public async Task<ActionResult<ListResponse<AdminUser>>> ListUsers(
        [FromQuery] string? q,
        [FromQuery] bool? blocked,
        [FromQuery] int? limit,
        [FromQuery] string? cursor,
        CancellationToken ct)
    {
        var (items, next) = await moderation.ListUsersAsync(q, blocked, limit, cursor);

        return Ok(new ListResponse<AdminUser>
        {
            Items = items.Select(AdminUser.From).ToList(),
            NextCursor = next,
            ServerTime = DateTimeOffset.UtcNow
        });
    }

    [HttpPut("users/{id:guid}/block")]
    public async Task<ActionResult<AdminUser>> BlockUser(Guid id, ReasonRequest request, CancellationToken ct)
    {
        var user = await moderation.BlockUserAsync(User.UserId(), id, request.Reason, ct);
        return Ok(AdminUser.From(user));
    }

    [HttpDelete("users/{id:guid}/block")]
    public async Task<ActionResult<AdminUser>> UnblockUser(Guid id, CancellationToken ct)
    {
        var user = await moderation.UnblockUserAsync(User.UserId(), id, ct);
        return Ok(AdminUser.From(user));
    }

    [HttpGet("audit")]
    public async Task<ActionResult<ListResponse<AuditRecord>>> ListAuditRecords(
        [FromQuery] Guid? auctionId,
        [FromQuery] Guid? userId,
        [FromQuery] int? limit,
        [FromQuery] string? cursor,
        CancellationToken ct)
    {
        var (items, next) = await moderation.ListAuditAsync(auctionId, userId, limit, cursor, ct);

        return Ok(new ListResponse<AuditRecord>
        {
            Items = items.Select(AuditRecord.From).ToList(),
            NextCursor = next,
            ServerTime = DateTimeOffset.UtcNow
        });
    }
}
