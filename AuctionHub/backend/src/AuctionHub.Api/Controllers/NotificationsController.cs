using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Route("notifications")]
public class NotificationsController (IIdentityService identity) : ControllerBase
{
    [Authorize, HttpGet]
    public Task<ActionResult<NotificationList>> ListNotifications
    (
        [FromQuery] bool? unreadOnly,
        [FromQuery] int? limit,
        [FromQuery] string? cursor,
        CancellationToken ct
    )
    {
        throw new NotImplementedException();
    }

    [Authorize, HttpPut("{id:guid}/read")]
    public Task<ActionResult<Notification>> MarkAsRead(Guid id, CancellationToken ct)
    {
        throw new NotImplementedException();
    }

    [Authorize, HttpGet("unread-count")]
    public Task<ActionResult<UnreadCountResponse>> GetUnreadCount(CancellationToken ct)
    {
        throw new NotImplementedException();
    }
}