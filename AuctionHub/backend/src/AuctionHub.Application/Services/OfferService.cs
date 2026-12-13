// Section 4.1, 6.2, 6.3, 7.3
//what this service does: Idempotent command orchestration, account/auction locks, offer persistence.

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using AuctionHub.Application.Interfaces;
using AuctionHub.Application.Models;

namespace AuctionHub.Application.Services;

public sealed class OfferService(
    IUnitOfWork uow,
    IIdempotencyStore idempotency,
    IUserRepository users,
    IAuctionRepository auctions,
    IAuctionTransitions transitions,
    IOfferRepository offers,
    IEnumerable<IAuctionPolicy> policies,
    IEventStreamService eventStream)
{
    private static readonly TimeSpan Retention = TimeSpan.FromDays(7);

    public async Task<OfferCommandResult> SubmitOfferAsync(
        Guid auctionId, Guid bidderId, Guid key, long amountCents, CancellationToken ct = default)
    {
        var path = $"/auctions/{auctionId}/offers";
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"POST {path} {amountCents}")));

        await uow.BeginAsync(ct);

        // Claim the (account, key) pair first; parallel duplicates wait here.
        await idempotency.LockKeyAsync(bidderId, key, ct);
        var stored = await idempotency.FindAsync(bidderId, key, ct);
        if (stored is not null)
        {
            var t = await uow.GetDbTimeAsync(ct);
            if (stored.ExpiresAt > t)
            {
                // A conflict is never stored: it must not overwrite the original record.
                return stored.RequestHash == hash
                    ? JsonSerializer.Deserialize<OfferCommandResult>(stored.Body)!
                    : OfferCommandResult.Rejected(409, "IDEMPOTENCY_CONFLICT",
                        "This Idempotency-Key was already used for a different request.", t);
            }
        }

        // Lock order: account (shared), then auction. Then read the decision time.
        var canParticipate = await users.LockForParticipationAsync(bidderId, ct);
        var locked = await auctions.GetForUpdateAsync(auctionId, ct);
        if (locked is null)
        {
            var decisionTime = await uow.GetDbTimeAsync(ct);
            return OfferCommandResult.Rejected(404, "NOT_FOUND", "Auction not found.", decisionTime);
        }

        var now = await uow.GetDbTimeAsync(ct);
        var auction = await transitions.ApplyDueAsync(locked, now, ct);

        // Retain 201 and 409 only. Always commit, so a transition applied above is never lost.
        async Task<OfferCommandResult> Finish(OfferCommandResult r)
        {
            if (r.Status is 201 or 409)
            {
                await idempotency.SaveAsync(bidderId, key,
                    new StoredResponse("POST", path, hash, r.Status, JsonSerializer.Serialize(r), now + Retention),
                    now, ct);
            }
            await uow.CommitAsync(ct);
            return r;
        }

        if (auction.State == AuctionState.DRAFT)
            return await Finish(OfferCommandResult.Rejected(404, "NOT_FOUND", "Auction not found.", now));

        if (!canParticipate)
            return await Finish(OfferCommandResult.Rejected(403, "ACCOUNT_BLOCKED", "Your account is blocked.", now));

        var error =
            auction.SellerId == bidderId ? AuctionError.Forbidden("You cannot bid on your own auction.")
            : auction.Type == AuctionType.DESCENDING ? AuctionError.InvalidState("Use the purchase endpoint for descending auctions.")
            : auction.State != AuctionState.ACTIVE ? AuctionError.NotActive()
            : null;

        var policy = policies.First(p => p.Type == auction.Type);
        List<Offer> existing = [];

        if (error is null)
        {
            var config = await auctions.GetPriceConfigAsync(auctionId, ct)
                ?? throw new InvalidOperationException($"Auction {auctionId} has no price config.");
            existing = await offers.ListByAuctionAsync(auctionId, ct);
            error = policy.ValidateOffer(config, existing, amountCents, bidderId, now,
                auction.StartAt!.Value, auction.EndAt!.Value);
        }

        if (error is not null)
        {
            var status = error.Code switch
            {
                AuctionErrorCode.VALIDATION_ERROR => 400,
                AuctionErrorCode.FORBIDDEN => 403,
                _ => 409
            };
            var details = error is { Code: AuctionErrorCode.BID_TOO_LOW, AmountCents: { } min }
                ? new Dictionary<string, long> { ["minimumBidCents"] = min }
                : null;
            return await Finish(OfferCommandResult.Rejected(status, error.Code.ToString(), error.Message, now, details));
        }

        var revision = auction.Revision + 1;
        var offer = new Offer
        {
            Id = Guid.NewGuid(),
            AuctionId = auctionId,
            BidderId = bidderId,
            Kind = policy.OfferKind,
            AmountCents = amountCents,
            Sequence = auction.OfferSequence + 1,
            AcceptedAt = now
        };

        // Sealed offers announce nothing (no amount/activity leak). previousHighBidderId is for the
        // worker's OUTBID notification only and must never reach public SSE payloads.
        string? payload = auction.Type == AuctionType.ASCENDING
            ? JsonSerializer.Serialize(new
            {
                auctionId,
                offerId = offer.Id,
                amountCents,
                sequence = offer.Sequence,
                revision,
                previousHighBidderId = existing.MaxBy(o => o.AmountCents)?.BidderId
            })
            : null;

        await offers.SaveAcceptedAsync(offer, revision, payload, ct);
        var result = await Finish(OfferCommandResult.Accepted(offer, revision, now));

        eventStream.PublishAuctionUpdated(auctionId, revision);

        return result;
    }

    public async Task<(bool Found, Offer? Offer)> GetMyOfferAsync(
        Guid auctionId, Guid userId, CancellationToken ct = default)
    {
        await uow.BeginAsync(ct); // read-only; never committed, disposal rolls it back

        var auction = await auctions.GetAsync(auctionId, ct);
        if (auction is null || auction.State == AuctionState.DRAFT) return (false, null);

        return (true, await offers.GetLatestByBidderAsync(auctionId, userId, ct));
    }

    // Null = not found / draft / not ascending. Cursor = last returned sequence.
    public async Task<(List<Offer> Items, long? NextCursor)?> GetOfferHistoryAsync(
        Guid auctionId, int? limit, long? cursor, CancellationToken ct = default)
    {
        await uow.BeginAsync(ct);

        var auction = await auctions.GetAsync(auctionId, ct);
        if (auction is null || auction.State == AuctionState.DRAFT || auction.Type != AuctionType.ASCENDING)
            return null;

        var take = Math.Clamp(limit ?? 20, 1, 100);
        var rows = await offers.ListPageAsync(auctionId, cursor, take + 1, ct);
        if (rows.Count <= take) return (rows, null);

        rows.RemoveAt(take);
        return (rows, rows[^1].Sequence);
    }
}
