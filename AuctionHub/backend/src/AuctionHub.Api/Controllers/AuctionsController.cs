using AuctionHub.Api.Auth;
using AuctionHub.Api.Contracts.Auctions;
using AuctionHub.Application.Interfaces;
using AuctionHub.Application.Models;
using AuctionHub.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Route("auctions")]
public class AuctionsController(AuctionService auctionService, AuctionQueryService queryService, IUserRepository users) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PublicAuctionList>> ListAuctions(
        [FromQuery] string? q,
        [FromQuery] string? category,
        [FromQuery(Name = "type")] string? type,
        [FromQuery] string? state,
        [FromQuery] int? limit,
        [FromQuery] string? cursor,
        CancellationToken ct)
    {
        Guid? viewerId = User.Identity?.IsAuthenticated == true ? User.UserId() : null;

        var page = await queryService.ListPublicAsync(q, category, type, state, limit, cursor, viewerId, ct);

        return Ok(new PublicAuctionList
        {
            Items = page.Items.Select(AuctionMapper.ToPublicDetail).ToList(),
            NextCursor = page.NextCursor,
            ServerTime = page.ServerTime,
        });
    }

    [Authorize, HttpPost]
    public async Task<ActionResult<AuctionDetail>> CreateAuctionDraft(CreateAuctionRequest request, CancellationToken ct)
    {    
        var sellerId = User.UserId();

        var auction = await auctionService.CreateDraftAsync(
        sellerId,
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
        var seller = await users.GetByIdAsync(sellerId);
        return StatusCode(201, AuctionMapper.ToDetail(auction, seller!.DisplayName, auction.UpdatedAt));
    }

    [Authorize, HttpGet("/me/auctions")]
    public async Task<ActionResult<PersonalAuctionList>> ListPersonalAuctions(
            [FromQuery] string? scope,
            [FromQuery] string? q,
            [FromQuery] string? category,
            [FromQuery(Name = "type")] string? type,
            [FromQuery] string? state,
            [FromQuery] int? limit,
            [FromQuery] string? cursor,
            CancellationToken ct
        )
    {
        var page = await queryService.ListPersonalAsync(
            User.UserId(), scope, q, category, type, state, limit, cursor, ct);

        return Ok(new PersonalAuctionList
        {
            Items = page.Items.Select(v => AuctionMapper.ToDetail(v)).ToList(),
            NextCursor = page.NextCursor,
            ServerTime = page.ServerTime,
        });
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AuctionDetail>> GetAuction(Guid id, CancellationToken ct)
    {
        Guid? viewerId = User.Identity?.IsAuthenticated == true ? User.UserId() : null;

        var view = await queryService.GetDetailAsync(id, viewerId, ct);
        return Ok(AuctionMapper.ToDetail(view));
    }

    [Authorize, HttpPatch("{id:guid}")]
    public async Task<ActionResult<AuctionDetail>> UpdateAuction(Guid id, UpdateAuctionRequest request, CancellationToken ct)
    {
        var sellerId = User.UserId();
        var seller = await users.GetByIdAsync(sellerId);

        // Omitted fields stay unset (keep current value); fields sent as null clear the draft value.
        var patch = new DraftPatch(
            Title: Patched(request, nameof(request.Title), request.Title),
            Description: Patched(request, nameof(request.Description), request.Description),
            Category: Patched(request, nameof(request.Category),
                request.Category is null ? (AuctionCategory?)null : Enum.Parse<AuctionCategory>(request.Category)),
            StartAt: Patched(request, nameof(request.StartAt), request.StartAt),
            EndAt: Patched(request, nameof(request.EndAt), request.EndAt),
            Pricing: Patched(request, nameof(request.Pricing), ToPriceConfig(request.Pricing)));

        var auction = await auctionService.UpdateDraftAsync(id, seller!.Id, patch, ct);

        return Ok(AuctionMapper.ToDetail(auction, seller.DisplayName, auction.UpdatedAt));
    }

    [Authorize, HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteAuction(Guid id, CancellationToken ct)
    {
        var sellerId = User.UserId();
        await auctionService.DeleteDraftAsync(id, sellerId, ct);
        return NoContent();
    }

    [Authorize, HttpPost("{id:guid}/publish")]
    public async Task<ActionResult<AuctionDetail>> PublishAuctionDraft(Guid id, CancellationToken ct)
    {
        var sellerId = User.UserId();
        var seller = await users.GetByIdAsync(sellerId);
        var auction = await auctionService.PublishAsync(id, sellerId, ct);
        return Ok(AuctionMapper.ToDetail(auction, seller!.DisplayName, auction.UpdatedAt));
    }
    [Authorize, HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult<AuctionDetail>> CancelAuction(Guid id, ReasonRequest request, CancellationToken ct)
    {
        var actorId = User.UserId();
        var auction = await auctionService.CancelAsync(id, actorId, request.Reason, ct);

        var seller = await users.GetByIdAsync(auction.SellerId);
        return Ok(AuctionMapper.ToDetail(auction, seller!.DisplayName, auction.UpdatedAt));
    }

    // Wraps a PATCH field: set only when the property was present in the JSON body.
    private static Optional<T> Patched<T>(UpdateAuctionRequest request, string propertyName, T value) =>
        request.Sent(propertyName) ? Optional<T>.Of(value) : default;

    private static AuctionPriceConfig? ToPriceConfig(AuctionPricing? pricing) =>
        pricing is null ? null : new AuctionPriceConfig
        {
            StartingPriceCents = pricing.StartingPriceCents,
            IncrementCents = pricing.IncrementCents,
            FloorPriceCents = pricing.FloorPriceCents,
            DecrementCents = pricing.DecrementCents,
            StepSeconds = pricing.StepSeconds,
            MinimumOfferCents = pricing.MinimumOfferCents,
        };
}