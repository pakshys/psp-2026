using AuctionHub.Api.Auth;
using AuctionHub.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Route("auctions")]
public class WatchlistController(WatchlistService watchlistService) : ControllerBase
{
    [Authorize, HttpPut("{id:guid}/watch")]
    public async Task<IActionResult> AddToWatchlist(Guid id, CancellationToken ct)
    {
        await watchlistService.AddAsync(User.UserId(), id, ct);
        return NoContent();
    }

    [Authorize, HttpDelete("{id:guid}/watch")]
    public async Task<IActionResult> RemoveFromWatchlist(Guid id, CancellationToken ct)
    {
        await watchlistService.RemoveAsync(User.UserId(), id, ct);
        return NoContent();
    }
}
