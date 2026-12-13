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

    public async Task<AuctionResult?> GetSettlementResultAsync(Guid auctionId, CancellationToken ct)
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

    public async Task<Auction?> GetAuctionAsync(Guid auctionId, CancellationToken ct)
    {
        var command = new CommandDefinition(
            "SELECT * FROM auctions WHERE id = @AuctionId",
            new { AuctionId = auctionId }, uow.Transaction, cancellationToken: ct);

        var auction = await uow.Connection.QuerySingleOrDefaultAsync<Auction>(command);
        if (auction is null) return null;

        var config = await GetPriceConfigAsync(auction.Id, ct);
        auction.PriceConfig = config ?? new AuctionPriceConfig { AuctionId = auction.Id };
        return auction;
    }

    public async Task<long?> GetHighestOfferAmountAsync(Guid auctionId, CancellationToken ct)
    {
        var command = new CommandDefinition(
            "SELECT MAX(amount_cents) FROM offers WHERE auction_id = @AuctionId",
            new { AuctionId = auctionId }, uow.Transaction, cancellationToken: ct);
        return await uow.Connection.QuerySingleAsync<long?>(command);
    }

    public async Task<bool> IsWatchingAsync(Guid userId, Guid auctionId, CancellationToken ct)
    {
        var command = new CommandDefinition(
            "SELECT EXISTS (SELECT 1 FROM watches WHERE user_id = @UserId AND auction_id = @AuctionId)",
            new { UserId = userId, AuctionId = auctionId }, uow.Transaction, cancellationToken: ct);
        return await uow.Connection.QuerySingleAsync<bool>(command);
    }

    public async Task<AuctionResult?> GetResultAsync(Guid auctionId, CancellationToken ct)
    {
        var command = new CommandDefinition(
            """
            SELECT auction_id, outcome::text AS outcome, winning_offer_id, winner_id,
                winning_amount_cents, settled_at
            FROM auction_results
            WHERE auction_id = @AuctionId
            """,
            new { AuctionId = auctionId }, uow.Transaction, cancellationToken: ct);
        return await uow.Connection.QuerySingleOrDefaultAsync<AuctionResult>(command);
    }

    public async Task<List<(Auction Auction, string SellerDisplayName)>> ListPublicAsync(
        AuctionListQuery query, DateTimeOffset now, CancellationToken ct)
    {
        var command = new CommandDefinition(
            """
            SELECT a.*,
                c.auction_id, c.starting_price_cents, c.increment_cents, c.floor_price_cents,
                c.decrement_cents, c.step_seconds, c.minimum_offer_cents,
                u.display_name
            FROM auctions a
            JOIN users u ON u.id = a.seller_id
            LEFT JOIN auction_price_configs c ON c.auction_id = a.id
            WHERE (a.state <> 'DRAFT' OR @Scope::text = 'selling')
            AND (@Scope::text IS NULL
                OR (@Scope::text = 'selling'       AND a.seller_id = @UserId::uuid)
                OR (@Scope::text = 'participating' AND EXISTS (SELECT 1 FROM offers o
                                                               WHERE o.auction_id = a.id AND o.bidder_id = @UserId::uuid))
                OR (@Scope::text = 'watching'      AND EXISTS (SELECT 1 FROM watches w
                                                               WHERE w.auction_id = a.id AND w.user_id = @UserId::uuid)))
            AND (@Q::text IS NULL
                OR a.title ILIKE '%' || @Q::text || '%'
                OR a.description ILIKE '%' || @Q::text || '%')
            AND (@Category::text IS NULL OR a.category::text = @Category::text)
            AND (@Type::text IS NULL OR a.type::text = @Type::text)
            AND (CASE
                    WHEN a.state IN ('SCHEDULED', 'ACTIVE') AND a.end_at <= @Now THEN 'FINALIZING'
                    WHEN a.state = 'SCHEDULED' AND a.start_at <= @Now THEN 'ACTIVE'
                    ELSE a.state::text
                END) = ANY(@States)
            AND (@AfterCreatedAt::timestamptz IS NULL
                OR (a.created_at, a.id) < (@AfterCreatedAt::timestamptz, @AfterId::uuid))
            ORDER BY a.created_at DESC, a.id DESC
            LIMIT @Take
            """,
            new
            {
                query.Q,
                Category = query.Category?.ToString(),
                Type = query.Type?.ToString(),
                query.States,
                Now = now,
                query.AfterCreatedAt,
                query.AfterId,
                query.Take,
                query.Scope,
                query.UserId
            },
            uow.Transaction, cancellationToken: ct);

        var rows = await uow.Connection.QueryAsync<Auction, AuctionPriceConfig, SellerRow, (Auction, string)>(
            command,
            (auction, config, seller) =>
            {
                auction.PriceConfig = config ?? new AuctionPriceConfig { AuctionId = auction.Id };
                return (auction, seller.DisplayName);
            },
            splitOn: "auction_id,display_name");

        return rows.ToList();
    }

    private class SellerRow
    {
        public string DisplayName { get; set; } = "";
    }
}
