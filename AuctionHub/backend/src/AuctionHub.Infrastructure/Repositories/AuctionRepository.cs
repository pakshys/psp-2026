using AuctionHub.Application.Interfaces;
using AuctionHub.Application.Models;
using AuctionHub.Infrastructure.Persistence;
using Dapper;

namespace AuctionHub.Infrastructure.Repositories;

public sealed class AuctionRepository(UnitOfWork uow) : IAuctionRepository
{
    private const string SnapshotColumns = "id, seller_id AS SellerId, type, state, start_at AS StartAt, end_at AS EndAt, revision, offer_sequence AS OfferSequence";

    public async Task<AuctionSnapshot?> GetAsync(Guid auctionId, CancellationToken ct)
    {
        var command = new CommandDefinition(
            $"SELECT {SnapshotColumns} FROM auctions WHERE id = @AuctionId",
            new { AuctionId = auctionId }, uow.Transaction, cancellationToken: ct);
        return await uow.Connection.QuerySingleOrDefaultAsync<AuctionSnapshot>(command);
    }

    public async Task<AuctionSnapshot?> GetForUpdateAsync(Guid auctionId, CancellationToken ct)
    {
        var command = new CommandDefinition(
            $"SELECT {SnapshotColumns} FROM auctions WHERE id = @AuctionId FOR UPDATE",
            new { AuctionId = auctionId }, uow.Transaction, cancellationToken: ct);
        return await uow.Connection.QuerySingleOrDefaultAsync<AuctionSnapshot>(command);
    }

    public async Task<Auction?> GetAuctionForUpdateAsync(Guid auctionId, CancellationToken ct)
    {
        var command = new CommandDefinition(
            """
            SELECT *
            FROM auctions
            WHERE id = @AuctionId
            FOR UPDATE
            """,
            new { AuctionId = auctionId }, uow.Transaction, cancellationToken: ct);

        Auction? auction = await uow.Connection.QuerySingleOrDefaultAsync<Auction>(command);

        if (auction is null)
        {
            return null;
        }
        
        AuctionPriceConfig? config = await GetPriceConfigAsync(auction.Id, ct);
        auction.PriceConfig = config ?? new AuctionPriceConfig{AuctionId = auction.Id};
        
        return auction;
    }

    public async Task<AuctionPriceConfig?> GetPriceConfigAsync(Guid auctionId, CancellationToken ct)
    {
        var command = new CommandDefinition(
            """
            SELECT auction_id AS AuctionId, starting_price_cents AS StartingPriceCents,
                   increment_cents AS IncrementCents, floor_price_cents AS FloorPriceCents,
                   decrement_cents AS DecrementCents, step_seconds AS StepSeconds,
                   minimum_offer_cents AS MinimumOfferCents
            FROM auction_price_configs
            WHERE auction_id = @AuctionId
            """,
            new { AuctionId = auctionId }, uow.Transaction, cancellationToken: ct);
        return await uow.Connection.QuerySingleOrDefaultAsync<AuctionPriceConfig>(command);
    }

    public async Task InsertAsync(Auction auction)
    {
        await uow.Connection.ExecuteAsync(
            """
            INSERT INTO auctions
            (id, seller_id, type, state, revision, offer_sequence, created_at, updated_at, title, description, category, start_at, end_at)
            VALUES
            (@Id, @SellerId, @Type::type, @State::state, @Revision, @OfferSequence, @CreatedAt, @UpdatedAt, @Title, @Description, @Category::category, @StartAt, @EndAt)
            """,
            new
            {
                auction.Id,
                auction.SellerId,
                Type = auction.Type.ToString(),
                State = auction.State.ToString(),
                auction.Revision,
                auction.OfferSequence,
                auction.CreatedAt,
                auction.UpdatedAt,
                auction.Title,
                auction.Description,
                Category = auction.Category?.ToString(),
                auction.StartAt,
                auction.EndAt
            },
            transaction: uow.Transaction
        );
        await uow.Connection.ExecuteAsync(
            """
            INSERT INTO auction_price_configs
            (auction_id, starting_price_cents, increment_cents, floor_price_cents, decrement_cents, step_seconds, minimum_offer_cents)
            VALUES
            (@AuctionId, @StartingPriceCents, @IncrementCents, @FloorPriceCents, @DecrementCents, @StepSeconds, @MinimumOfferCents)
            """,
            auction.PriceConfig,
            transaction: uow.Transaction
        );
    }

    public async Task UpdateDraftAsync(Auction auction, CancellationToken ct)
    {
        int updated = await uow.Connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE auctions
            SET title = @Title,
                description = @Description,
                category = @Category::category,
                start_at = @StartAt,
                end_at = @EndAt,
                revision = @Revision,
                updated_at = @UpdatedAt
            WHERE id = @Id AND state = 'DRAFT'
            """,
            new
            {
                auction.Id,
                auction.Title,
                auction.Description,
                Category = auction.Category?.ToString(),
                auction.StartAt,
                auction.EndAt,
                auction.Revision,
                auction.UpdatedAt
            },
            uow.Transaction, cancellationToken: ct));

        if (updated != 1)
            throw new InvalidOperationException($"Auction {auction.Id} is not a draft or does not exist.");

        await uow.Connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE auction_price_configs
            SET starting_price_cents = @StartingPriceCents,
                increment_cents = @IncrementCents,
                floor_price_cents = @FloorPriceCents,
                decrement_cents = @DecrementCents,
                step_seconds = @StepSeconds,
                minimum_offer_cents = @MinimumOfferCents
            WHERE auction_id = @AuctionId
            """,
            auction.PriceConfig,
            uow.Transaction, cancellationToken: ct));
    }

    public async Task DeleteDraftAsync(Guid auctionId, CancellationToken ct)
    {
        int deleted = await uow.Connection.ExecuteAsync(new CommandDefinition(
            "DELETE FROM auctions WHERE id = @AuctionId AND state = 'DRAFT'",
            new { AuctionId = auctionId }, uow.Transaction, cancellationToken: ct));

        if (deleted != 1)
            throw new InvalidOperationException($"Auction {auctionId} is not a draft or does not exist.");
    }

    public async Task MarkPublishedAsync(Auction auction, CancellationToken ct)
    {
        int updated = await uow.Connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE auctions
            SET state = 'SCHEDULED',
                title = @Title,
                description = @Description,
                revision = @Revision,
                updated_at = @UpdatedAt
            WHERE id = @Id AND state = 'DRAFT'
            """,
            new { auction.Id, auction.Title, auction.Description, auction.Revision, auction.UpdatedAt },
            uow.Transaction, cancellationToken: ct));

        if (updated != 1)
            throw new InvalidOperationException($"Auction {auction.Id} is not a draft or does not exist.");

        await uow.Connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO audit_actions (actor_id, auction_id, target_user_id, action, reason, created_at)
            VALUES (@SellerId, @Id, NULL, 'PUBLISHED', NULL, @UpdatedAt)
            """,
            new { auction.SellerId, auction.Id, auction.UpdatedAt },
            uow.Transaction, cancellationToken: ct));
    }

    public async Task MarkCancelledAsync(Auction auction, CancellationToken ct)
    {
        int updated = await uow.Connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE auctions
            SET state = 'CANCELLED',
                cancelled_at = @CancelledAt,
                cancelled_by = @CancelledBy,
                cancellation_reason = @CancellationReason,
                revision = @Revision,
                updated_at = @UpdatedAt
            WHERE id = @Id AND state IN ('SCHEDULED', 'ACTIVE')
            """,
            new
            {
                auction.Id,
                auction.CancelledAt,
                auction.CancelledBy,
                auction.CancellationReason,
                auction.Revision,
                auction.UpdatedAt
            },
            uow.Transaction, cancellationToken: ct));

        if (updated != 1)
            throw new InvalidOperationException($"Auction {auction.Id} is not cancellable.");

        await uow.Connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO audit_actions (actor_id, auction_id, target_user_id, action, reason, created_at)
            VALUES (@CancelledBy, @Id, NULL, 'CANCELLED', @CancellationReason, @UpdatedAt);

            INSERT INTO outbox_events (auction_id, kind, payload, occurred_at, attempts, next_attempt_at)
            VALUES (@Id, 'AUCTION_CANCELLED', '{}'::jsonb, @UpdatedAt, 0, @UpdatedAt);
            """,
            new { auction.Id, auction.CancelledBy, auction.CancellationReason, auction.UpdatedAt },
            uow.Transaction, cancellationToken: ct));
    }

    public async Task<AuctionResult?> GetResultAsync(Guid auctionId, CancellationToken ct)
    {
        var command = new CommandDefinition(
            """
            SELECT auction_id AS AuctionId,
                   outcome,
                   winning_offer_id AS WinningOfferId,
                   winner_id AS WinnerId,
                   winning_amount_cents AS WinningAmountCents,
                   settled_at AS SettledAt
            FROM auction_results
            WHERE auction_id = @AuctionId
            """,
            new { AuctionId = auctionId }, uow.Transaction, cancellationToken: ct);
        return await uow.Connection.QuerySingleOrDefaultAsync<AuctionResult>(command);
    }

    public async Task SettlePurchaseAsync(AuctionResult result, long revision, DateTimeOffset now, CancellationToken ct)
    {
        var command = new CommandDefinition(
            """
            INSERT INTO auction_results
                   (auction_id, outcome, winning_offer_id, winner_id, winning_amount_cents, settled_at)
            VALUES (@AuctionId, @Outcome::outcome, @WinningOfferId, @WinnerId, @WinningAmountCents, @SettledAt);

            UPDATE auctions
            SET state = 'ENDED', ended_at = @SettledAt, revision = @Revision,
                updated_at = @SettledAt
            WHERE id = @AuctionId;

            INSERT INTO audit_actions (actor_id, auction_id, action, created_at)
            VALUES (@WinnerId, @AuctionId, 'SETTLED', @SettledAt);

            INSERT INTO outbox_events
                   (auction_id, kind, payload, occurred_at, attempts, next_attempt_at)
            VALUES (@AuctionId, 'AUCTION_ENDED', '{}'::jsonb, @SettledAt, 0, @SettledAt);
            """,
            new
            {
                AuctionId = result.AuctionId,
                Outcome = result.Outcome.ToString(),
                result.WinningOfferId,
                result.WinnerId,
                result.WinningAmountCents,
                SettledAt = now,
                Revision = revision
            },
            uow.Transaction,
            cancellationToken: ct);
        await uow.Connection.ExecuteAsync(command);
    }
}