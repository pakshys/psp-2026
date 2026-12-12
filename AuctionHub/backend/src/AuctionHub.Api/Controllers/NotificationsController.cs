using AuctionHub.Api.Auth;
using AuctionHub.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Route("notifications")]
public class NotificationsController(NotificationService notificationService) : ControllerBase
{
    [Authorize, HttpGet]
    public async Task<ActionResult<Contracts.Notifications.NotificationList>> ListNotifications(
        [FromQuery] bool? unreadOnly,
        [FromQuery] int? limit,
        [FromQuery] string? cursor,
        CancellationToken ct
    )
    {
        var list = await notificationService.ListAsync(
            User.UserId(),
            unreadOnly,
            limit,
            cursor,
            ct
        );

        return StatusCode(
            200,
            new
            {
                list.NextCursor,
                list.ServerTime,
                Items = list.Items.Select(ToContract).ToArray(),
            }
        );
    }

    [Authorize, HttpPut("{id:guid}/read")]
    public async Task<ActionResult<Notification>> MarkAsRead(Guid id, CancellationToken ct)
    {
        var notification = await notificationService.MarkReadAsync(id, User.UserId(), ct);

        if (notification is not null)
            return StatusCode(200, ToContract(notification));
        else
            return StatusCode(404);
    }

    [Authorize, HttpGet("unread-count")]
    public async Task<ActionResult<UnreadCountResponse>> GetUnreadCount(CancellationToken ct)
    {
        var count = await notificationService.UnreadCountAsync(User.UserId(), ct);
        return StatusCode(200, new { count.Count, count.ServerTime });
    }

    private static Notification ToContract(Domain.Notifications.Notification n) =>
        new()
        {
            Id = n.Id,
            Type = n.Type.ToString(),
            AuctionId = n.AuctionId,
            Title = n.Title,
            Body = n.Body,
            CreatedAt = n.CreatedAt,
            ReadAt = n.ReadAt,
        };
}
