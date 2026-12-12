using AuctionHub.Application.Interfaces;
using AuctionHub.Application.Models;
using AuctionHub.Domain.Accounts;
using AuctionHub.Infrastructure.Persistence;
using Dapper;
using Npgsql;

namespace AuctionHub.Infrastructure.Repositories;

public class UserRepository(NpgsqlDataSource db, UnitOfWork uow) : IUserRepository
{
    public async Task InsertAsync(User user)
    {
        await using var connection = await db.OpenConnectionAsync();

        await connection.ExecuteAsync(
            """
            INSERT INTO users
            (id, email, display_name, password_hash, role, blocked_at, created_at)
            VALUES
            (@Id, @Email, @DisplayName, @PasswordHash, @Role::role, @BlockedAt, @CreatedAt)
            """,
            new
            {
                user.Id,
                user.Email,
                user.DisplayName,
                user.PasswordHash,
                Role = user.Role.ToString(),
                user.BlockedAt,
                user.CreatedAt
            }
        );
    }

    public async Task<User?> GetByIdAsync(Guid id)
    {
        await using var connection = await db.OpenConnectionAsync();

        return await connection.QuerySingleOrDefaultAsync<User>(
            """
            SELECT id, email, display_name, password_hash, role, blocked_at, created_at
            FROM users
            WHERE id = @Id
            """,
            new { Id = id }
        );
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        await using var connection = await db.OpenConnectionAsync();

        return await connection.QuerySingleOrDefaultAsync<User>(
            """
            SELECT id, email, display_name, password_hash, role, blocked_at, created_at
            FROM users
            WHERE email = @Email
            """,
            new { Email = email }
        );
    }

    public async Task<User?> GetByIdForUpdateAsync(Guid id, CancellationToken ct)
    {
        return await uow.Connection.QuerySingleOrDefaultAsync<User>(new CommandDefinition(
            """
            SELECT id, email, display_name, password_hash, role, blocket_at, created_at
            FROM users
            WHERE id= @Id
            FOR UPDATE
            """,
            new { Id = id },
            uow.Transaction,
            cancellationToken: ct
        ));
    }

    public async Task<bool> BlockAsync(Guid id, DateTimeOffset now, CancellationToken ct)
    {
        var rowsAffected = await uow.Connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE users
            SET blocked_at = @Now
            WHERE id = @Id
                AND blocked_at IS NULL
            """,
            new
            {
                Now = now,
                Id = id
            },
            uow.Transaction,
            cancellationToken: ct
        ));

        return rowsAffected == 1;
    }

    public async Task<bool> UnblockAsync(Guid id, CancellationToken ct)
    {
        var rowsAffected = await uow.Connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE users
            SET blocked_at = null
            WHERE id = @Id
                AND blocked_at IS NOT NULL
            """,
            new
            { Id = id },
            uow.Transaction,
            cancellationToken: ct
        ));

        return rowsAffected == 1;
    }

    public async Task<List<UserSummary>> ListAsync(
        string? q, bool? blocked, DateTimeOffset? cursorCreatedAt, Guid? cursorId, int limit)
    {
        await using var connection = await db.OpenConnectionAsync();

        var rowsAffected = await connection.QueryAsync<UserSummary>(
            """
            SELECT id, email, display_name, role, blocked_at, created_at
            FROM users
            WHERE (@Q::text IS NULL
                OR email ILIKE '%' || @Q || '%'
                OR display_name ILIKE '%' || @Q || '%')
                AND (@Blocked::boolean IS NULL OR (blocked_at IS NOT NULL) = @Blocked)
                AND (@CursorCreatedAt::timestamptz IS NULL
                    OR (created_at, id) < (@CursorCreatedAt, @CursorId))
            ORDER BY created_at DESC, id DESC
            LIMIT @Limit    
            """,
            new
            {
                Q = q,
                Blocked = blocked,
                CursorCreatedAt = cursorCreatedAt,
                CursorId = cursorId,
                Limit = limit
            }
        );
        return rowsAffected.ToList();
    }

    public async Task<bool> LockForParticipationAsync(Guid userId, CancellationToken ct)
    {
        var command = new CommandDefinition(
            """
            WITH locked AS (
                SELECT id, blocked_at
                FROM users
                WHERE id = @UserId
                FOR SHARE
            )
            SELECT
                EXISTS (SELECT 1 FROM locked) AS found,
                EXISTS (SELECT 1 FROM locked WHERE blocked_at IS NULL) AS can_participate
            """,
            new { UserId = userId },
            uow.Transaction,
            cancellationToken: ct
        );

        var state = await uow.Connection.QuerySingleAsync<UserParticipationState>(command);
        return state.Found && state.CanParticipate;
    }

    private sealed record UserParticipationState(bool Found, bool CanParticipate);
}