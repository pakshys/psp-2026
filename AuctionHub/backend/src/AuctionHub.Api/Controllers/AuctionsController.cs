using AuctionHub.Api.Contracts.Auctions;
using AuctionHub.Application.Interfaces;
using AuctionHub.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Route("auctions")]
public class AuctionsController(AuctionService auctionService, IUserRepository users) : ControllerBase
{
    [HttpGet]
    public Task<ActionResult<PublicAuctionList>> ListAuctions(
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

    // [Authorize, HttpPost]
    [AllowAnonymous, HttpPost]   // TEMPORARY until auth exists

    public async Task<ActionResult<AuctionDetail>> CreateAuctionDraft(CreateAuctionRequest request, CancellationToken ct)
    {    
        var seller = await users.GetByEmailAsync("seller@example.com");   // TEMPORARY

        var auction = await auctionService.CreateDraftAsync(
        seller!.Id,
        Enum.Parse<global::AuctionType>(request.Type.ToString()),
        request.Title,
        request.Description,
        request.Category is null ? null : Enum.Parse<AuctionCategory>(request.Category),
        request.StartAt,
        request.EndAt,
        new AuctionPriceConfig
        {
            StartingPriceCents = request.Pricing?.StartingPriceCents,
            IncrementCents = request.Pricing?.IncrementCents,
            FloorPriceCents = request.Pricing?.FloorPriceCents,
            DecrementCents = request.Pricing?.DecrementCents,
            StepSeconds = request.Pricing?.StepSeconds,
            MinimumOfferCents = request.Pricing?.MinimumOfferCents,
        },
        ct);

        return StatusCode(201, AuctionMapper.ToDetail(auction, seller.DisplayName, auction.UpdatedAt));
    }

    [Authorize, HttpGet("/me/auctions")]
    public Task<ActionResult<PersonalAuctionList>> ListPersonalAuctions(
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