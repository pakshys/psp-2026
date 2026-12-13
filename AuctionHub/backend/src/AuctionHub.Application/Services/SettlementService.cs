// Section 4.1, 7.1, 7.2, 7.4
// Idempotent purchases and atomic auction result creation.

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using AuctionHub.Application.Interfaces;
using AuctionHub.Application.Models;

namespace AuctionHub.Application.Services;

public sealed class SettlementService(
    IUnitOfWork uow,
    IIdempotencyStore idempotency,
    IUserRepository users,
    IAuctionRepository auctions,
    IAuctionTransitions transitions,
    IOfferRepository offers,
    IEventStreamService eventStream,
    IEnumerable<IAuctionPolicy> policies)
{
    private static readonly TimeSpan Retention = TimeSpan.FromDays(7);

    public async Task<PurchaseCommandResult> PurchaseAsync(
        Guid auctionId,
        Guid buyerId,
        Guid key,
        long expectedPriceCents,
        CancellationToken ct = default)
    {
        var path = $"/auctions/{auctionId}/purchase";
        var hash = Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes($"POST {path} {expectedPriceCents}")));

        await uow.BeginAsync(ct);
        await idempotency.LockKeyAsync(buyerId, key, ct);

        var stored = await idempotency.FindAsync(buyerId, key, ct);
        if (stored is not null)
        {
            var replayTime = await uow.GetDbTimeAsync(ct);
            if (stored.ExpiresAt > replayTime)
            {
                if (stored.RequestHash != hash)
                    return PurchaseCommandResult.Rejected(409, "IDEMPOTENCY_CONFLICT",
                        "This Idempotency-Key was already used for a different request.", replayTime);

                return JsonSerializer.Deserialize<PurchaseCommandResult>(stored.Body)!;
            }
        }

        var canParticipate = await users.LockForParticipationAsync(buyerId, ct);
        var locked = await auctions.GetForUpdateAsync(auctionId, ct);
        if (locked is null)
        {
            var missingTime = await uow.GetDbTimeAsync(ct);
            return await Finish(PurchaseCommandResult.Rejected(404, "NOT_FOUND", "Auction not found.", missingTime),
                buyerId, key, hash, path, missingTime, null, ct);
        }

        var now = await uow.GetDbTimeAsync(ct);
        var auction = await transitions.ApplyDueAsync(locked, now, ct);

        if (auction.State == AuctionState.DRAFT)
            return await Finish(PurchaseCommandResult.Rejected(404, "NOT_FOUND", "Auction not found.", now),
                buyerId, key, hash, path, now, null, ct);

        if (!canParticipate)
            return await Finish(PurchaseCommandResult.Rejected(403, "ACCOUNT_BLOCKED", "Your account is blocked.", now),
                buyerId, key, hash, path, now, null, ct);

        AuctionError? error = auction.SellerId == buyerId
            ? AuctionError.Forbidden("You cannot purchase your own auction.")
            : auction.Type != AuctionType.DESCENDING
                ? AuctionError.InvalidState("Use the offers endpoint for this auction type.")
                : auction.State != AuctionState.ACTIVE
                    ? AuctionError.NotActive()
                    : null;

        var policy = policies.First(p => p.Type == AuctionType.DESCENDING);
        if (error is null)
        {
            var config = await auctions.GetPriceConfigAsync(auctionId, ct)
                ?? throw new InvalidOperationException($"Auction {auctionId} has no price config.");
            var existing = await offers.ListByAuctionAsync(auctionId, ct);
            error = policy.ValidateOffer(config, existing, expectedPriceCents, buyerId, now,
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
            IReadOnlyDictionary<string, long>? details = error.AmountCents is { } amount
                ? new Dictionary<string, long> { [error.Code == AuctionErrorCode.BID_TOO_LOW ? "minimumBidCents" : "currentPriceCents"] = amount }
                : null;
            return await Finish(PurchaseCommandResult.Rejected(status, error.Code.ToString(), error.Message, now, details),
                buyerId, key, hash, path, now, auction.Revision, ct);
        }

        var revision = auction.Revision + 1;
        var offer = new Offer
        {
            Id = Guid.NewGuid(),
            AuctionId = auctionId,
            BidderId = buyerId,
            Kind = OfferKind.PURCHASE,
            AmountCents = expectedPriceCents,
            Sequence = auction.OfferSequence + 1,
            AcceptedAt = now
        };

        await offers.SaveAcceptedAsync(offer, revision, null, ct);
        var result = AuctionResult.Sold(auctionId, now, offer);
        await auctions.SettlePurchaseAsync(result, revision + 1, now, ct);

        return await Finish(PurchaseCommandResult.Accepted(offer, revision + 1, result, now),
            buyerId, key, hash, path, now, revision, ct);

        async Task<PurchaseCommandResult> Finish(
            PurchaseCommandResult response,
            Guid accountId,
            Guid keyId,
            string requestHash,
            string requestPath,
            DateTimeOffset decisionTime,
            long? revision,
            CancellationToken cancellationToken)
        {
            if (response.Status is 201 or 409)
            {
                await idempotency.SaveAsync(accountId, keyId,
                    new StoredResponse("POST", requestPath, requestHash, response.Status,
                        JsonSerializer.Serialize(response), decisionTime + Retention),
                    decisionTime, cancellationToken);
            }
            await uow.CommitAsync(cancellationToken);

            if (revision is not null)
                eventStream.PublishAuctionUpdated(auctionId, revision.Value);

            return response;
        }
    }

    public async Task<AuctionResultView> GetSettlementResultAsync(Guid auctionId, CancellationToken ct = default)
    {
        await uow.BeginAsync(ct);
        var auction = await auctions.GetForUpdateAsync(auctionId, ct);
        if (auction is null || auction.State == AuctionState.DRAFT)
        {
            var missingTime = await uow.GetDbTimeAsync(ct);
            await uow.CommitAsync(ct);
            return new AuctionResultView(false, null, missingTime);
        }

        var now = await uow.GetDbTimeAsync(ct);
        auction = await transitions.ApplyDueAsync(auction, now, ct);
        var result = await auctions.GetSettlementResultAsync(auctionId, ct);
        await uow.CommitAsync(ct);
        return new AuctionResultView(true, result, now);
    }

    public async Task<CounterpartView> GetContactAsync(Guid auctionId, Guid requesterId, CancellationToken ct = default)
    {
        await uow.BeginAsync(ct);
        var auction = await auctions.GetAsync(auctionId, ct);
        var now = await uow.GetDbTimeAsync(ct);
        if (auction is null || auction.State == AuctionState.DRAFT)
            return new CounterpartView(false, false, null, now);

        auction = await transitions.ApplyDueAsync(auction, now, ct);
        var result = await auctions.GetSettlementResultAsync(auctionId, ct);
        if (result?.Outcome != AuctionOutcome.SOLD || result.WinnerId is null)
            return new CounterpartView(false, false, null, now) { Status = CounterpartStatus.NotSettled };

        if (requesterId != auction.SellerId && requesterId != result.WinnerId.Value)
        {
            await uow.CommitAsync(ct);
            return new CounterpartView(true, false, null, now) { Status = CounterpartStatus.Unauthorized };
        }

        var counterpartId = requesterId == auction.SellerId ? result.WinnerId.Value : auction.SellerId;
        var counterpart = await users.GetByIdAsync(counterpartId);
        await uow.CommitAsync(ct);
        return new CounterpartView(true, true, counterpart, now) { Status = CounterpartStatus.Ready };
    }
}
