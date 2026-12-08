using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Route("auctions")]
public class AuctionsController : ControllerBase
{
    [HttpGet]
    public Task<ActionResult<PublicAuctionList>> ListAuctions
        (
            [FromQuery] string? q,
            [FromQuery] string? category,
            [FromQuery] string? auctionType,
            [FromQuery] string? state,
            [FromQuery] int? limit,
            [FromQuery] string? cursor,
            CancellationToken ct
        )

    {    
        throw new NotImplementedException();
    }

    [Authorize, HttpPost]
    public Task<ActionResult<AuctionDetail>> CreateAuctionDraft(CreateAuctionRequest request, CancellationToken ct)
    {    
        throw new NotImplementedException();
    }

    [Authorize, HttpGet("/me/auctions")]
    public Task<ActionResult<PersonalAuctionList>> ListPersonalAuctions
        (
            [FromQuery] string scope,
            [FromQuery] string? q,
            [FromQuery] string? category,
            [FromQuery] string? auctionType,
            [FromQuery] string? state,
            [FromQuery] int? limit,
            [FromQuery] string? cursor,
            CancellationToken ct
        )
    {
        throw new NotImplementedException();
    }

    [HttpGet("{id:guid}")]
    public Task<ActionResult<AuctionDetail>> GetAuction(Guid id, CancellationToken ct)
    {
        throw new NotImplementedException();
    }

    [Authorize, HttpPatch("{id:guid}")]
    public Task<ActionResult<AuctionDetail>> UpdateAuction(Guid id, UpdateAuctionRequest request, CancellationToken ct)
    {    
        throw new NotImplementedException();
    }

    [Authorize, HttpDelete("{id:guid}")]
    public Task<IActionResult> DeleteAuction(Guid id, CancellationToken ct)
    {
        throw new NotImplementedException();
    }

    [Authorize, HttpPost("{id:guid}/publish")]
    public Task<ActionResult<AuctionDetail>> PublishAuctionDraft(Guid id, CancellationToken ct)
    {    
        throw new NotImplementedException();
    }
    [Authorize, HttpPost("{id:guid}/cancel")]
    public Task<ActionResult<AuctionDetail>> CancelAuction(Guid id, ReasonRequest request, CancellationToken ct)
    {    
        throw new NotImplementedException();
    }
}