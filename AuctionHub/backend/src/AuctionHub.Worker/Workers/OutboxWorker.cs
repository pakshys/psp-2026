using Dapper;
using Npgsql;

namespace AuctionHub.Worker.Workers;

public class OutboxWorker(NpgsqlDataSource db, ILogger<OutboxWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            bool processed = false;
            try
            {
                processed = await ProcessOneAsync(token);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "OutboxWorker outer loop failed");
            }

            if (!processed)
                await Task.Delay(1000, token);
        }
    }

    private async Task<bool> ProcessOneAsync(CancellationToken token)
    {
        await using var connection = await db.OpenConnectionAsync(token);
        await using var transaction = await connection.BeginTransactionAsync(token);

        var outboxEvent = await connection.QueryFirstOrDefaultAsync<OutboxEventRow>(
            new CommandDefinition(
                """
                SELECT id, auction_id, kind, occurred_at
                FROM outbox_events
                WHERE processed_at IS NULL AND next_attempt_at <= clock_timestamp()
                ORDER BY occurred_at
                LIMIT 1
                FOR UPDATE SKIP LOCKED
                """,
                transaction: transaction,
                cancellationToken: token
            )
        );

        if (outboxEvent is null)
            return false;

        var state = new State(outboxEvent, connection, transaction, token);
        try
        {
            await HandleAsync(state);
            await PublishAuctionUpdatedAsync(state);

            await state.ExecuteAsync(
                "UPDATE outbox_events SET processed_at = clock_timestamp() WHERE id = @Id",
                new { outboxEvent.Id }
            );

            await transaction.CommitAsync(token);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await transaction.RollbackAsync(token);
            await UpdateFailedEventAsync(ex, outboxEvent, token);
        }

        return true;
    }

    private static Task PublishAuctionUpdatedAsync(State state)
    {
        var reason = state.Event.Kind switch
        {
            OutboxKind.AUCTION_STARTED => "STARTED",
            OutboxKind.BID_ACCEPTED => "OFFER_ACCEPTED",
            OutboxKind.AUCTION_ENDED => "ENDED",
            OutboxKind.AUCTION_CANCELLED => "CANCELLED",
            _ => null,
        };

        if (reason is null)
            return Task.CompletedTask;

        return state.ExecuteAsync(
            """
            SELECT pg_notify('auction_updated', json_build_object('auctionId', id, 'revision', revision, 'reason', @Reason::text)::text)
            FROM auctions WHERE id = @AuctionId
            """,
            new { state.Event.AuctionId, Reason = reason }
        );
    }

    private async Task UpdateFailedEventAsync(
        Exception ex,
        OutboxEventRow outboxEvent,
        CancellationToken token
    )
    {
        // new connection / transaction, since this runs after rolling back
        await using var connection = await db.OpenConnectionAsync(token);

        int attempts = await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(
                """
                UPDATE outbox_events
                SET attempts = attempts + 1,
                    next_attempt_at = clock_timestamp() + LEAST(power(2, attempts), 300) * interval '1 second'
                WHERE id = @Id
                RETURNING attempts
                """,
                parameters: new { outboxEvent.Id },
                cancellationToken: token
            )
        );

        if (attempts >= 10)
            logger.LogCritical(
                ex,
                "Outbox event {Id} failed {Attempts} times",
                outboxEvent.Id,
                attempts
            );
    }

    private Task HandleAsync(State state) =>
        state.Event.Kind switch
        {
            OutboxKind.AUCTION_STARTED => Task.CompletedTask,
            OutboxKind.AUCTION_ENDED => HandleAuctionEndedAsync(state),
            OutboxKind.AUCTION_CANCELLED => HandleAuctionCancelledAsync(state),
            OutboxKind.STARTING_SOON => HandleStartingSoonAsync(state),
            OutboxKind.ENDING_SOON => HandleEndingSoonAsync(state),
            OutboxKind.BID_ACCEPTED => HandleBidAcceptedAsync(state),
            _ => throw new Exception($"Unhandled event kind: {state.Event.Kind}."),
        };

    private async Task HandleStartingSoonAsync(State state)
    {
        var auction = await GetAuctionAsync(state);

        if (auction.State != AuctionState.SCHEDULED)
            return;

        await NotifyAsync(
            state,
            NotificationType.STARTING_SOON,
            "Auction starting soon",
            $"{auction.Title} starts in 5 minutes.",
            await GetWatchersAsync(state)
        );
    }

    private async Task HandleEndingSoonAsync(State state)
    {
        var auction = await GetAuctionAsync(state);

        if (auction.State is AuctionState.ENDED or AuctionState.CANCELLED)
            return;

        var recipients = await GetWatchersAsync(state);
        if (auction.Type != AuctionType.DESCENDING)
            recipients = recipients.Concat(await GetBiddersAsync(state)).ToArray();

        await NotifyAsync(
            state,
            NotificationType.ENDING_SOON,
            "Auction ending soon",
            $"{auction.Title} ends in 5 minutes.",
            recipients
        );
    }

    private async Task HandleBidAcceptedAsync(State state)
    {
        var bidders = await state.QueryAsync<Guid>(
            """
            SELECT bidder_id
            FROM offers
            WHERE auction_id = @AuctionId AND kind = 'BID' AND accepted_at <= @OccurredAt
            ORDER BY sequence DESC
            LIMIT 2
            """,
            new { state.Event.AuctionId, state.Event.OccurredAt }
        );

        if (bidders.Length < 2 || bidders[0] == bidders[1])
            return;

        var auction = await GetAuctionAsync(state);

        await NotifyAsync(
            state,
            NotificationType.OUTBID,
            "You were outbid",
            $"Your offer on {auction.Title} has been outbid.",
            [bidders[1]]
        );
    }

    private async Task HandleAuctionEndedAsync(State state)
    {
        var auction = await GetAuctionAsync(state);

        var result = await state.QuerySingleAsync<ResultRow>(
            "SELECT outcome, winner_id FROM auction_results WHERE auction_id = @AuctionId",
            new { state.Event.AuctionId }
        );

        if (result.Outcome == AuctionOutcome.SOLD && result.WinnerId is not null)
        {
            await NotifyAsync(
                state,
                NotificationType.WON,
                "You have won an auction",
                $"You have won the auction: {auction.Title}!",
                [result.WinnerId.Value]
            );
        }

        await NotifyAsync(
            state,
            NotificationType.SELLER_RESULT,
            "Your auction has ended",
            $"{auction.Title} has ended.",
            [auction.SellerId]
        );

        var others = (await GetWatchersAsync(state))
            .Concat(await GetBiddersAsync(state))
            .Where(id => id != auction.SellerId && id != result.WinnerId)
            .ToArray();

        await NotifyAsync(
            state,
            NotificationType.ENDED,
            "Auction ended",
            $"{auction.Title} has ended.",
            others
        );
    }

    private async Task HandleAuctionCancelledAsync(State state)
    {
        var auction = await GetAuctionAsync(state);

        var recipients = (await GetWatchersAsync(state))
            .Concat(await GetBiddersAsync(state))
            .Append(auction.SellerId)
            .Where(id => id != auction.CancelledBy)
            .ToArray();

        await NotifyAsync(
            state,
            NotificationType.CANCELLED,
            "Auction cancelled",
            $"{auction.Title} has been cancelled.",
            recipients
        );
    }

    private static async Task<AuctionRow> GetAuctionAsync(State state) =>
        await state.QuerySingleAsync<AuctionRow>(
            "SELECT title, seller_id, type, state, cancelled_by FROM auctions WHERE id = @AuctionId",
            new { state.Event.AuctionId }
        );

    private static Task<Guid[]> GetWatchersAsync(State state) =>
        state.QueryAsync<Guid>(
            "SELECT user_id FROM watches WHERE auction_id = @AuctionId",
            new { state.Event.AuctionId }
        );

    private static Task<Guid[]> GetBiddersAsync(State state) =>
        state.QueryAsync<Guid>(
            "SELECT DISTINCT bidder_id FROM offers WHERE auction_id = @AuctionId",
            new { state.Event.AuctionId }
        );

    private static async Task NotifyAsync(
        State state,
        NotificationType type,
        string title,
        string body,
        Guid[] recipients
    )
    {
        if (recipients.Length == 0)
            return;

        await state.ExecuteAsync(
            """
            INSERT INTO notifications
                   (id,               recipient_id, event_id, auction_id, type,                     title,  body,  created_at)
            SELECT gen_random_uuid(), u.id,         @EventId, @AuctionId, @Type::notification_type, @Title, @Body, clock_timestamp()
            FROM users u
            WHERE u.id = ANY(@Recipients) AND u.blocked_at IS NULL
            ON CONFLICT (recipient_id, event_id, type) DO NOTHING
            """,
            new
            {
                EventId = state.Event.Id,
                state.Event.AuctionId,
                Type = type.ToString(),
                Title = title,
                Body = body,
                Recipients = recipients,
            }
        );

        await state.ExecuteAsync(
            """
            INSERT INTO push_deliveries
                   (id,               notification_id, subscription_id, state,     attempts, next_attempt_at,   expires_at)
            SELECT gen_random_uuid(), n.id,            s.id,            'PENDING', 0,        clock_timestamp(), n.created_at + interval '24 hours'
            FROM notifications n
            JOIN push_subscriptions s ON s.user_id = n.recipient_id AND s.disabled_at IS NULL
            WHERE n.event_id = @EventId AND n.type = @Type::notification_type
            ON CONFLICT (notification_id, subscription_id) DO NOTHING
            """,
            new { EventId = state.Event.Id, Type = type.ToString() }
        );

        await state.ExecuteAsync(
            """
            SELECT pg_notify('inbox_updated', json_build_object('userId', u.id, 'reason', 'CREATED')::text)
            FROM users u
            WHERE u.id = ANY(@Recipients) AND u.blocked_at IS NULL
            """,
            new { Recipients = recipients }
        );
    }

    private record OutboxEventRow(Guid Id, Guid AuctionId, OutboxKind Kind, DateTime OccurredAt);

    private record AuctionRow(
        string Title,
        Guid SellerId,
        AuctionType Type,
        AuctionState State,
        Guid? CancelledBy
    );

    private record ResultRow(AuctionOutcome Outcome, Guid? WinnerId);

    private record State(
        OutboxEventRow Event,
        NpgsqlConnection Connection,
        NpgsqlTransaction Transaction,
        CancellationToken Token
    )
    {
        public async Task<T> QuerySingleAsync<T>(string sql, object parameters) =>
            await Connection.QuerySingleAsync<T>(
                new CommandDefinition(sql, parameters, Transaction, cancellationToken: Token)
            );

        public async Task<T[]> QueryAsync<T>(string sql, object parameters) =>
            (
                await Connection.QueryAsync<T>(
                    new CommandDefinition(sql, parameters, Transaction, cancellationToken: Token)
                )
            ).ToArray();

        public Task ExecuteAsync(string sql, object param) =>
            Connection.ExecuteAsync(
                new CommandDefinition(sql, param, Transaction, cancellationToken: Token)
            );
    }
}
