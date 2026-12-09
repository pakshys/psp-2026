using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Route("auctions")]
public class WatchlistController (IIdentityService identity) : ControllerBase
{
    [Authorize, HttpPut("{id:guid}/watch")]
    public Task<IActionResult> AddToWatchlist(Guid id, CancellationToken ct)
    {
        throw new NotImplementedException();
    }

    [Authorize, HttpDelete("{id:guid}/watch")]
    public Task<IActionResult> RemoveFromWatchlist(Guid id, CancellationToken ct)
    {
        throw new NotImplementedException();
    }
}