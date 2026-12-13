using AuctionHub.Application.Interfaces;
using AuctionHub.Domain.Moderation;
using AuctionHub.Infrastructure.Persistence;
using Dapper;
using Npgsql;

namespace AuctionHub.Infrastructure.Repositories;

public class AuditRepository(NpgsqlDataSource db, UnitOfWork uow) : IAuditRepository
{
    public async Task InsertAsync(AuditAction action, CancellationToken ct)
    {
        await uow.Connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO audit_actions
            (id, actor_id, auction_id, target_user_id, action, reason, created_at)
            VALUES
            (@Id, @ActorId, @AuctionId, @TargetUserId, @Action::audit_action, @Reason, @CreatedAt)
            """,
            new
            {
                action.Id,
                action.ActorId,
                action.AuctionId,
                action.TargetUserId,
                Action = action.Action.ToString(),
                action.Reason,
                action.CreatedAt
            },
            uow.Transaction,
            cancellationToken: ct
        ));
    }
    
    public async Task<List<AuditAction>> ListAsync(
        Guid? auctionId,
        Guid? userId,
        DateTimeOffset? cursorCreatedAt,
        Guid? cursorId,
        int limit,
        CancellationToken ct)
    {
        await using var connection = await db.OpenConnectionAsync(ct);

        var rowsAffected = await connection.QueryAsync<AuditAction>(new CommandDefinition(
            """
            SELECT id, actor_id, auction_id, target_user_id, action, reason, created_at
            FROM audit_actions
            WHERE (@AuctionId::uuid IS NULL OR auction_id = @AuctionId)
                AND (@UserId::uuid IS NULL OR actor_id = @UserId OR target_user_id = @UserId)
                AND (@CursorCreatedAt::timestamptz IS NULL
                    OR (created_at, id) < (@CursorCreatedAt, @CursorId))
            ORDER BY created_at DESC, id DESC
            LIMIT @Limit 
            """,
            new
            {
                AuctionId = auctionId,
                UserId = userId,
                CursorCreatedAt = cursorCreatedAt,
                CursorId = cursorId,
                Limit = limit
            },
            cancellationToken: ct
        ));

        return rowsAffected.ToList();
    }
}