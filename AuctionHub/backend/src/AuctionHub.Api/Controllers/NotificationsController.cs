using AuctionHub.Application.Interfaces;
using AuctionHub.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Route("notifications")]
public class NotificationsController(
    IUserRepository users,
    // IIdentityService identity, // TEMPORARY until auth exists
    NotificationService notificationService
) : ControllerBase
{
    private async Task<Guid> UserId() => (await users.GetByEmailAsync("seller@example.com"))!.Id; // TEMPORARY until auth exists

    // [Authorize, HttpGet]
    [AllowAnonymous, HttpGet] // TEMPORARY until auth exists
    public async Task<ActionResult<Contracts.Notifications.NotificationList>> ListNotifications(
        [FromQuery] bool? unreadOnly,
        [FromQuery] int? limit,
        [FromQuery] string? cursor,
        CancellationToken ct
    )
    {
        var list = await notificationService.ListAsync(
            await UserId(),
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

    // [Authorize, HttpPut("{id:guid}/read")]
    [AllowAnonymous, HttpPut("{id:guid}/read")] // TEMPORARY until auth exists
    public async Task<ActionResult<Notification>> MarkAsRead(Guid id, CancellationToken ct)
    {
        var notification = await notificationService.MarkReadAsync(id, ct);

        if (notification is not null)
            return StatusCode(200, ToContract(notification));
        else
            return StatusCode(404);
    }

    // [Authorize, HttpGet("unread-count")]
    [AllowAnonymous, HttpGet("unread-count")] // TEMPORARY until auth exists
    public async Task<ActionResult<UnreadCountResponse>> GetUnreadCount(CancellationToken ct)
    {
        var count = await notificationService.UnreadCountAsync(await UserId(), ct);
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
