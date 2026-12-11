using AuctionHub.Application.Interfaces;
using AuctionHub.Infrastructure.Persistence;
using AuctionHub.Infrastructure.Repositories;
using Dapper;
using Npgsql;

namespace AuctionHub.Worker.Workers;

public class Scheduler(
    NpgsqlDataSource db,
    ILogger<Scheduler> logger,
    IEnumerable<IAuctionPolicy> policies) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                await ProcessDueAuctionsAsync(token);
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

    private async Task ProcessDueAuctionsAsync(CancellationToken ct)
    {
        await using var connection = await db.OpenConnectionAsync(ct);
        var ids = (await connection.QueryAsync<Guid>(
            new CommandDefinition(
                """
                SELECT id
                FROM auctions
                WHERE (state = 'SCHEDULED' AND start_at <= clock_timestamp())
                   OR (state = 'ACTIVE' AND end_at <= clock_timestamp())
                ORDER BY COALESCE(start_at, end_at)
                """,
                cancellationToken: ct))).ToArray();

        foreach (var id in ids)
        {
            try
            {
                await using var uow = new UnitOfWork(db);
                await uow.BeginAsync(ct);

                var auction = await new AuctionRepository(uow).GetForUpdateAsync(id, ct);
                if (auction is null)
                {
                    await uow.CommitAsync(ct);
                    continue;
                }

                var now = await uow.GetDbTimeAsync(ct);
                await new AuctionTransitions(uow, policies).ApplyDueAsync(auction, now, ct);
                await uow.CommitAsync(ct);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Due auction transition failed {AuctionId}", id);
            }
        }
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
                transaction: transaction)
        ).ToArray();

        if (ids.Length == 0)
            return;

        await connection.ExecuteAsync(
            $$"""
            WITH new_events AS (
                INSERT INTO outbox_events
                       (id, auction_id, kind, payload, occurred_at, processed_at, attempts, next_attempt_at, lease_until, recipient_cursor)
                SELECT gen_random_uuid(), a.id, '{{kind}}', '{}', clock_timestamp(), NULL, 0, clock_timestamp(), NULL, NULL
                FROM auctions a
                WHERE a.id = ANY(@AuctionIds)
                  AND NOT EXISTS (
                      SELECT 1 FROM reminder_markers m
                      WHERE m.auction_id = a.id AND m.kind = '{{kind}}'
                  )
                RETURNING id, auction_id
            )
            INSERT INTO reminder_markers (auction_id, kind, event_id)
            SELECT auction_id, '{{kind}}', id
            FROM new_events
            """,
            new { AuctionIds = ids },
            transaction: transaction);

        await transaction.CommitAsync();
    }
}
