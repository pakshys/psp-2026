using Dapper;
using Npgsql;

namespace AuctionHub.Worker.Workers;

public class Scheduler(NpgsqlDataSource db, ILogger<Scheduler> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                await StartAuctionsAsync();
                await SettleAuctionsAsync();
                await CreateStartingSoonRemindersAsync();
                await CreateEndingSoonRemindersAsync();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Scheduler outer loop failed");
            }

            await Task.Delay(1000, token);
        }
    }

    private async Task StartAuctionsAsync()
    {
        await using var connection = await db.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        var ids = (
            await connection.QueryAsync<Guid>(
                """
                SELECT id
                FROM auctions
                WHERE state = 'SCHEDULED' AND
                      clock_timestamp() >= start_at AND
                      clock_timestamp() < end_at
                FOR UPDATE SKIP LOCKED
                """,
                transaction: transaction
            )
        ).ToArray();

        if (ids.Length == 0)
            return;

        await connection.ExecuteAsync(
            """
            UPDATE auctions
            SET state = 'ACTIVE', revision = revision + 1, updated_at = clock_timestamp()
            WHERE id = ANY(@ids);

            INSERT INTO outbox_events
                   (auction_id, kind,              payload, occurred_at,       attempts, next_attempt_at)
            SELECT id,          'AUCTION_STARTED', '{}',    clock_timestamp(), 0,        clock_timestamp()
            FROM auctions
            WHERE id = ANY(@ids)
            """,
            new { ids },
            transaction: transaction
        );

        await transaction.CommitAsync();
    }

    private async Task SettleAuctionsAsync()
    {
        await using var connection = await db.OpenConnectionAsync();

        var ids = (
            await connection.QueryAsync<Guid>(
                """
                SELECT id
                FROM auctions
                WHERE state IN ('SCHEDULED', 'ACTIVE') AND
                      end_at <= clock_timestamp()
                ORDER BY end_at
                """
            )
        ).ToArray();

        foreach (var id in ids)
            try
            {
                await SettleAsync(id);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "SettleAsync failed {AuctionId}", id);
            }
    }

    private record OfferRow(
        Guid Id,
        Guid AuctionId,
        Guid BidderId,
        OfferKind Kind,
        long AmountCents,
        long Sequence,
        DateTime AcceptedAt
    );

    private async Task<bool> SettleAsync(Guid auctionId)
    {
        await using var connection = await db.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        var typeStr = await connection.ExecuteScalarAsync<string>(
            """
            SELECT type
            FROM auctions
            WHERE id = @Id AND
                  state IN ('SCHEDULED', 'ACTIVE') AND
                  end_at <= clock_timestamp()
            FOR UPDATE SKIP LOCKED
            """,
            new { Id = auctionId },
            transaction: transaction
        );

        if (typeStr is null)
            return false;

        var type = Enum.Parse<AuctionType>(typeStr);

        var offers = (
            await connection.QueryAsync<OfferRow>(
                """
                SELECT *
                FROM offers
                WHERE auction_id = @auctionId
                ORDER BY sequence
                """,
                new { auctionId },
                transaction: transaction
            )
        )
            .Select(row => new Offer
            {
                Id = row.Id,
                AuctionId = row.AuctionId,
                BidderId = row.BidderId,
                Kind = row.Kind,
                AmountCents = row.AmountCents,
                Sequence = row.Sequence,
                AcceptedAt = row.AcceptedAt,
            })
            .ToList();

        IAuctionPolicy policy = type switch
        {
            AuctionType.ASCENDING => new AscendingPolicy(),
            AuctionType.DESCENDING => new DescendingPolicy(),
            AuctionType.SEALED => new SealedPolicy(),
            _ => throw new Exception($"Unhandled auction type: {typeStr}"),
        };

        var now = await connection.ExecuteScalarAsync<DateTime>(
            "SELECT clock_timestamp()",
            transaction: transaction
        );

        var result = policy.Settle(auctionId, offers, now);

        await connection.ExecuteAsync(
            """
            INSERT INTO auction_results
                   (auction_id, outcome,           winning_offer_id, winner_id, winning_amount_cents, settled_at)
            VALUES (@AuctionId, @Outcome::outcome, @WinningOfferId,  @WinnerId, @WinningAmountCents,  @SettledAt)
            ON CONFLICT (auction_id) DO NOTHING
            """,
            new
            {
                result.AuctionId,
                Outcome = result.Outcome.ToString(),
                result.WinningOfferId,
                result.WinnerId,
                result.WinningAmountCents,
                result.SettledAt,
            },
            transaction: transaction
        );

        await connection.ExecuteAsync(
            """
            UPDATE auctions
            SET state = 'ENDED', ended_at = clock_timestamp(), revision = revision + 1, updated_at = clock_timestamp()
            WHERE id = @auctionId;

            INSERT INTO outbox_events
                   (auction_id, kind,            payload, occurred_at,       attempts, next_attempt_at)
            VALUES (@auctionId, 'AUCTION_ENDED', '{}',    clock_timestamp(), 0,        clock_timestamp());

            INSERT INTO audit_actions
                   (id,                actor_id, auction_id, target_user_id, action,    reason, created_at       )
            VALUES (gen_random_uuid(), NULL,     @auctionId, NULL,           'SETTLED', NULL,   clock_timestamp())
            """,
            new { auctionId },
            transaction
        );

        await transaction.CommitAsync();

        return true;
    }

    private Task CreateStartingSoonRemindersAsync() =>
        CreateRemindersAsync("SCHEDULED", "start_at", "STARTING_SOON");

    private Task CreateEndingSoonRemindersAsync() =>
        CreateRemindersAsync("ACTIVE", "end_at", "ENDING_SOON");

    private async Task CreateRemindersAsync(string state, string time, string kind)
    {
        await using var connection = await db.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        var ids = (
            await connection.QueryAsync<Guid>(
                $"""
                SELECT id
                FROM auctions
                WHERE state = '{state}' AND
                      clock_timestamp() >= {time} - interval '5 minutes' AND
                      clock_timestamp() < {time}
                FOR UPDATE SKIP LOCKED
                """,
                transaction: transaction
            )
        ).ToArray();

        if (ids.Length == 0)
            return;

        await connection.ExecuteAsync(
            $$"""
            WITH new_events AS (
                INSERT INTO outbox_events
                       (id,               auction_id, kind,       payload, occurred_at,       processed_at, attempts, next_attempt_at,   lease_until, recipient_cursor)
                SELECT gen_random_uuid(), a.id,       '{{kind}}', '{}',    clock_timestamp(), NULL,         0,        clock_timestamp(), NULL,        NULL
                FROM auctions a
                WHERE a.id = ANY(@AuctionIds) AND
                      NOT EXISTS (
                          SELECT 1 FROM reminder_markers m
                          WHERE m.auction_id = a.id AND
                                m.kind = '{{kind}}'
                      )
                RETURNING id, auction_id
            )
            INSERT INTO reminder_markers (auction_id, kind, event_id)
            SELECT auction_id, '{{kind}}', id
            FROM new_events
            """,
            new { AuctionIds = ids },
            transaction: transaction
        );

        await transaction.CommitAsync();
    }
}
