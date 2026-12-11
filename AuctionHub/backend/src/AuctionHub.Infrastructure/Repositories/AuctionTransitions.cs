using AuctionHub.Application.Interfaces;
using AuctionHub.Application.Models;
using AuctionHub.Infrastructure.Persistence;
using Dapper;

namespace AuctionHub.Infrastructure.Repositories;

public sealed class AuctionTransitions(UnitOfWork uow, IEnumerable<IAuctionPolicy> policies) : IAuctionTransitions
{
    public async Task<AuctionSnapshot> ApplyDueAsync(AuctionSnapshot auction, DateTimeOffset now, CancellationToken ct)
    {
        if (auction.State == AuctionState.SCHEDULED && auction.StartAt.HasValue && now >= auction.StartAt.Value)
        {
            var started = new CommandDefinition(
                """
                UPDATE auctions
                SET state = 'ACTIVE', revision = revision + 1, updated_at = @Now
                WHERE id = @AuctionId;

                INSERT INTO outbox_events
                       (auction_id, kind, payload, occurred_at, attempts, next_attempt_at)
                VALUES (@AuctionId, 'AUCTION_STARTED', '{}'::jsonb, @Now, 0, @Now)
                """,
                new { AuctionId = auction.Id, Now = now },
                uow.Transaction,
                cancellationToken: ct);

            await uow.Connection.ExecuteAsync(started);
            auction = auction with { State = AuctionState.ACTIVE, Revision = auction.Revision + 1 };
        }

        if (auction.State == AuctionState.ACTIVE && auction.EndAt.HasValue && now >= auction.EndAt.Value)
        {
            var offers = (await uow.Connection.QueryAsync<Offer>(
                new CommandDefinition(
                    """
                    SELECT id, auction_id AS AuctionId, bidder_id AS BidderId, kind,
                           amount_cents AS AmountCents, sequence, accepted_at AS AcceptedAt
                    FROM offers
                    WHERE auction_id = @AuctionId
                    ORDER BY sequence
                    """,
                    new { AuctionId = auction.Id },
                    uow.Transaction,
                    cancellationToken: ct))).ToList();

            var policy = policies.FirstOrDefault(p => p.Type == auction.Type)
                ?? throw new InvalidOperationException($"No auction policy found for {auction.Type}");
            var result = policy.Settle(auction.Id, offers, now);

            await uow.Connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO auction_results
                       (auction_id, outcome, winning_offer_id, winner_id, winning_amount_cents, settled_at)
                VALUES (@AuctionId, @Outcome::outcome, @WinningOfferId, @WinnerId, @WinningAmountCents, @SettledAt)
                """,
                new
                {
                    AuctionId = result.AuctionId,
                    Outcome = result.Outcome.ToString(),
                    result.WinningOfferId,
                    result.WinnerId,
                    result.WinningAmountCents,
                    SettledAt = now
                },
                uow.Transaction,
                cancellationToken: ct));

            await uow.Connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE auctions
                SET state = 'ENDED', ended_at = @EndAt, revision = revision + 1, updated_at = @Now
                WHERE id = @AuctionId;

                INSERT INTO outbox_events
                       (auction_id, kind, payload, occurred_at, attempts, next_attempt_at)
                VALUES (@AuctionId, 'AUCTION_ENDED', '{}'::jsonb, @Now, 0, @Now);

                INSERT INTO audit_actions
                       (actor_id, auction_id, target_user_id, action, reason, created_at)
                VALUES (NULL, @AuctionId, NULL, 'SETTLED', NULL, @Now)
                """,
                new { AuctionId = auction.Id, EndAt = auction.EndAt!.Value, Now = now },
                uow.Transaction,
                cancellationToken: ct));

            auction = auction with { State = AuctionState.ENDED, Revision = auction.Revision + 1 };
        }

        return auction;
    }
}
