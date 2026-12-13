using AuctionHub.Api.Auth;
using AuctionHub.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Route("events")]
public class EventsController(IEventStreamService eventStream) : ControllerBase
{
    [Authorize, HttpGet]
    [Produces("text/event-stream")]
    public IResult SubscribeToEvents(
        [FromQuery] string? auctionIds,
        CancellationToken ct)
    {
        var parsedIds = new List<Guid>();
        if (!string.IsNullOrWhiteSpace(auctionIds))
        {
            foreach (var raw in auctionIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!Guid.TryParse(raw, out var guid))
                {
                    return Results.BadRequest("Invalid auctionId.");
                }

                parsedIds.Add(guid);
            }
        }

        HttpContext.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();
        Response.Headers.CacheControl = "no-cache";
        Response.Headers["X-Accel-Buffering"] = "no";

        return TypedResults.ServerSentEvents(
            eventStream.SubscribeAsync(User.UserId(), parsedIds, ct));
    }
}
