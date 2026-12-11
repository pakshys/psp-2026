using System.Text;
using AuctionHub.Api.Contracts.Common;
using AuctionHub.Api.Contracts.Offers;
using AuctionHub.Application.Interfaces;
using AuctionHub.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Route("auctions/{id:guid}")]
public class OffersController(IIdentityService identity, OfferService offers, IUnitOfWork uow) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("offers")]
    public async Task<ActionResult<OfferHistoryList>> GetOfferHistory(
        Guid id,
        [FromQuery] int? limit,
        [FromQuery] string? cursor,
        CancellationToken ct)
    {
        long? sequence = null;
        if (cursor is not null)
        {
            if (!TryDecodeCursor(cursor, out var decoded))
                return StatusCode(StatusCodes.Status400BadRequest,
                    Error("INVALID_CURSOR", "The cursor is invalid."));
            sequence = decoded;
        }

        var result = await offers.GetOfferHistoryAsync(id, limit, sequence, ct);
        if (result is null)
        {
            var notFoundTime = await uow.GetDbTimeAsync(ct);
            return StatusCode(StatusCodes.Status404NotFound,
                Error("NOT_FOUND", "Offer history not found.", serverTime: notFoundTime));
        }

        var historyTime = await uow.GetDbTimeAsync(ct);
        var items = result.Value.Items.Select(o => new PublicOffer
        {
            Id = o.Id,
            AmountCents = o.AmountCents,
            Sequence = o.Sequence,
            AcceptedAt = o.AcceptedAt
        }).ToList();
        string? nextCursor = result.Value.NextCursor is { } next
            ? EncodeCursor(next)
            : null;

        return Ok(new OfferHistoryList
        {
            NextCursor = nextCursor,
            ServerTime = historyTime,
            Items = items
        });
    }

    [Authorize]
    [HttpPost("offers")]
    public async Task<ActionResult<AcceptedOfferResponse>> SubmitOffer(
        Guid id,
        [FromBody] CreateOfferRequest request,
        CancellationToken ct)
    {
        if (!Request.Headers.TryGetValue("Idempotency-Key", out var values)
            || !Guid.TryParse(values.ToString(), out var key))
            return StatusCode(StatusCodes.Status400BadRequest,
                Error("MISSING_IDEMPOTENCY_KEY", "Idempotency-Key must be a UUID."));

        var userId = identity.GetCurrentUserId(User);
        if (userId is null)
            return StatusCode(StatusCodes.Status401Unauthorized,
                Error("UNAUTHENTICATED", "Authentication is required."));

        var result = await offers.SubmitOfferAsync(id, userId.Value, key, request.AmountCents, ct);
        if (result.Status == StatusCodes.Status201Created)
        {
            return StatusCode(StatusCodes.Status201Created, new AcceptedOfferResponse
            {
                Offer = OfferMapper.ToDto(result.Offer!),
                Revision = result.Revision,
                ServerTime = result.ServerTime
            });
        }

        return StatusCode(result.Status, Error(result.ErrorCode!, result.ErrorMessage!,
            result.ErrorDetails, result.ServerTime));
    }

    [Authorize]
    [HttpGet("my-offer")]
    public async Task<ActionResult<MyOfferResponse>> GetMyOffer(Guid id, CancellationToken ct)
    {
        var userId = identity.GetCurrentUserId(User);
        if (userId is null)
            return StatusCode(StatusCodes.Status401Unauthorized,
                Error("UNAUTHENTICATED", "Authentication is required."));

        var result = await offers.GetMyOfferAsync(id, userId.Value, ct);
        if (!result.Found)
        {
            var notFoundTime = await uow.GetDbTimeAsync(ct);
            return StatusCode(StatusCodes.Status404NotFound,
                Error("NOT_FOUND", "Auction or offer not found.", serverTime: notFoundTime));
        }

        var myOfferTime = await uow.GetDbTimeAsync(ct);
        return Ok(new MyOfferResponse
        {
            Offer = result.Offer is null ? null : OfferMapper.ToDto(result.Offer),
            ServerTime = myOfferTime
        });
    }

    private ErrorResponse Error(
        string code,
        string message,
        object? details = null,
        DateTimeOffset? serverTime = null)
        => new(
            new ErrorInfo(code, message, details, HttpContext.TraceIdentifier),
            serverTime ?? DateTimeOffset.UtcNow);

    private static string EncodeCursor(long sequence)
        => Convert.ToBase64String(Encoding.UTF8.GetBytes(sequence.ToString("D")))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static bool TryDecodeCursor(string cursor, out long sequence)
    {
        sequence = 0;
        try
        {
            var padded = cursor.Replace('-', '+').Replace('_', '/');
            padded += new string('=', (4 - padded.Length % 4) % 4);
            var bytes = Convert.FromBase64String(padded);
            return long.TryParse(Encoding.UTF8.GetString(bytes), out sequence) && sequence >= 0;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
