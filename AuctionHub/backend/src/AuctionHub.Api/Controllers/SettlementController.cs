using AuctionHub.Api.Contracts.Common;
using AuctionHub.Api.Contracts.Offers;
using AuctionHub.Application.Interfaces;
using AuctionHub.Application.Models;
using AuctionHub.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Route("auctions/{id:guid}")]
public class SettlementController(IIdentityService identity, SettlementService settlement) : ControllerBase
{
    [Authorize]
    [HttpPost("purchase")]
    public async Task<ActionResult<PurchaseResponse>> PurchaseAuction(
        Guid id,
        [FromBody] PurchaseRequest request,
        CancellationToken ct)
    {
        if (!Request.Headers.TryGetValue("Idempotency-Key", out var values)
            || !Guid.TryParse(values.ToString(), out var key))
        {
            return StatusCode(StatusCodes.Status400BadRequest,
                Error("MISSING_IDEMPOTENCY_KEY", "Idempotency-Key must be a UUID."));
        }

        var userId = identity.GetCurrentUserId(User);
        if (userId is null)
        {
            return StatusCode(StatusCodes.Status401Unauthorized,
                Error("UNAUTHENTICATED", "Authentication is required."));
        }

        var result = await settlement.PurchaseAsync(id, userId.Value, key, request.ExpectedPriceCents, ct);
        if (result.Status == StatusCodes.Status201Created)
        {
            return StatusCode(StatusCodes.Status201Created, new PurchaseResponse
            {
                Offer = OfferMapper.ToDto(result.Offer!),
                Revision = result.Revision,
                ServerTime = result.ServerTime,
                Result = ToApiResult(result.Result!)
            });
        }

        return StatusCode(result.Status, Error(result.ErrorCode!, result.ErrorMessage!,
            result.ErrorDetails, result.ServerTime));
    }

    [AllowAnonymous]
    [HttpGet("result")]
    public async Task<ActionResult<ResultResponse>> GetAuctionResult(Guid id, CancellationToken ct)
    {
        var view = await settlement.GetSettlementResultAsync(id, ct);
        if (!view.Found)
        {
            return StatusCode(StatusCodes.Status404NotFound,
                Error("NOT_FOUND", "Auction not found.", serverTime: view.ServerTime));
        }

        return Ok(new ResultResponse
        {
            Result = view.Result is null ? null : ToApiResult(view.Result),
            ServerTime = view.ServerTime
        });
    }

    [Authorize]
    [HttpGet("contact")]
    public async Task<ActionResult<ContactResponse>> GetTransactionContact(Guid id, CancellationToken ct)
    {
        var userId = identity.GetCurrentUserId(User);
        if (userId is null)
        {
            return StatusCode(StatusCodes.Status401Unauthorized,
                Error("UNAUTHENTICATED", "Authentication is required."));
        }

        var view = await settlement.GetContactAsync(id, userId.Value, ct);
        if (view.Status == CounterpartStatus.Missing)
        {
            return StatusCode(StatusCodes.Status404NotFound,
                Error("NOT_FOUND", "Auction not found.", serverTime: view.ServerTime));
        }

        if (view.Status == CounterpartStatus.NotSettled)
        {
            return StatusCode(StatusCodes.Status409Conflict,
                Error("INVALID_STATE", "The auction is not settled as SOLD.", serverTime: view.ServerTime));
        }

        if (view.Status == CounterpartStatus.Unauthorized)
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                Error("FORBIDDEN", "Only the seller and winning account may view transaction contact.",
                    serverTime: view.ServerTime));
        }

        if (!view.Authorized)
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                Error("FORBIDDEN", "Only the seller and winning account may view transaction contact.",
                    serverTime: view.ServerTime));
        }

        return Ok(new ContactResponse
        {
            DisplayName = view.Counterpart!.DisplayName,
            Email = view.Counterpart.Email,
            ServerTime = view.ServerTime
        });
    }

    private static AuctionResult ToApiResult(global::AuctionResult result) => new()
    {
        Outcome = result.Outcome switch
        {
            global::AuctionOutcome.SOLD => AuctionOutcome.SOLD,
            global::AuctionOutcome.UNSOLD => AuctionOutcome.UNSOLD,
            _ => throw new InvalidOperationException($"Unknown auction outcome: {result.Outcome}")
        },
        WinningAmountCents = result.WinningAmountCents,
        SettledAt = result.SettledAt
    };

    private ErrorResponse Error(
        string code,
        string message,
        object? details = null,
        DateTimeOffset? serverTime = null)
        => new(
            new ErrorInfo(code, message, details, HttpContext.TraceIdentifier),
            serverTime ?? DateTimeOffset.UtcNow);
}
