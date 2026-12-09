using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Route("events")]
public class EventsController : ControllerBase
{
    [Authorize, HttpGet]
    [Produces("text/event-stream")]
    public Task SubscribeToEvents(CancellationToken ct)
    {
        throw new NotImplementedException();
    }
}