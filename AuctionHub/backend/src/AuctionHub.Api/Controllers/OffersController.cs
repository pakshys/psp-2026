
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Route("auctions/{id:guid}")]
public class OffersController(IIdentityService identity) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("offers")]
    public Task<ActionResult<OfferHistoryList>> GetOfferHistory(
        Guid id,
        [FromQuery] int? limit,
        [FromQuery] string? cursor,
        CancellationToken ct)
    {
        throw new NotImplementedException();
    }

    [Authorize]
    [HttpPost("offers")]
    public Task<ActionResult<AcceptedOfferResponse>> SubmitOffer(
        Guid id,
        [FromBody] CreateOfferRequest request,
        CancellationToken ct)
    {
        throw new NotImplementedException();
    }

    [Authorize]
    [HttpGet("my-offer")]
    public Task<ActionResult<MyOfferResponse>> GetMyOffer(
        Guid id,
        CancellationToken ct)
    {
        throw new NotImplementedException();
    }
}
