using AuctionHub.Application.Interfaces;
using AuctionHub.Domain.Accounts;
using AuctionHub.Infrastructure.Persistence;
using Dapper;
using Npgsql;

namespace AuctionHub.Infrastructure.Repositories;

public class SessionRepository(NpgsqlDataSource db, UnitOfWork uow) : ISessionRepository
{
    public async Task InsertAsync(Session session)
    {
        await using var connection = await db.OpenConnectionAsync();

        await connection.ExecuteAsync(
            """
            INSERT INTO sessions
            (id, user_id, token_hash, csrf_token_hash, created_at, expires_at, revoked_at, device_label)
            VALUES 
            (@Id, @UserId, @TokenHash, @CsrfTokenHash, @CreatedAt, @ExpiresAt, @RevokedAt, @DeviceLabel)
            """,
            session
        );
    }

    public async Task<Session?> GetByTokenHashAsync(string tokenHash)
    {
        await using var connection = await db.OpenConnectionAsync();

        return await connection.QuerySingleOrDefaultAsync<Session>(
            """
            SELECT id, user_id, token_hash, csrf_token_hash, created_at, expires_at, revoked_at, device_label
            FROM sessions
            WHERE token_hash = @TokenHash
            """,
            new { TokenHash = tokenHash }
        );
    }

    public async Task<List<Session>> GetAllActiveByUserIdAsync(Guid userId, DateTimeOffset now)
    {
        await using var connection = await db.OpenConnectionAsync();

        var sessions = await connection.QueryAsync<Session>(
            """
            SELECT id, user_id, token_hash, csrf_token_hash, created_at, expires_at, revoked_at, device_label
            FROM sessions
            WHERE user_id = @UserId
                AND revoked_at IS NULL
                AND expires_at > @Now
            """,
            new 
            {
                UserId = userId,
                Now = now
            }
        );

        return sessions.ToList();
    }

    public async Task<bool> RevokeAsync(Guid sessionId, Guid userId, DateTimeOffset now)
    {
        await using var connection = await db.OpenConnectionAsync();

        var rowsAffected = await connection.ExecuteAsync(
            """
            UPDATE sessions
            SET revoked_at = @Now
            WHERE id = @SessionId
                AND user_id = @UserId
                AND revoked_at IS NULL
            """,
            new
            {
                Now = now,
                SessionId = sessionId,
                UserId = userId
            }
        );

        return rowsAffected == 1;
    }

    public async Task<int> RevokeAllAsync(Guid userId, DateTimeOffset now, CancellationToken ct)
    {
        var rowsAffected = await uow.Connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE sessions
            SET revoked_at = @Now
            WHERE user_id = @UserId
                AND revoked_at IS NULL
            """,
            new
            {
                Now = now,
                UserId = userId
            },
            uow.Transaction,
            cancellationToken: ct
        ));

        return rowsAffected;
    }

    public async Task<bool> UpdateCsrfTokenHashAsync(Guid sessionId, string newHash)
    {
        await using var connection = await db.OpenConnectionAsync();

        var rowsAffected = await connection.ExecuteAsync(
            """
            UPDATE sessions
            SET csrf_token_hash = @NewHash
            WHERE id = @SessionId
            """,
            new
            {
                NewHash = newHash,
                SessionId = sessionId
            }
        );

        return rowsAffected == 1;
    }

    public async Task<Session?> GetByIdAsync(Guid sessionId)
    {
        await using var connection = await db.OpenConnectionAsync();

        return await connection.QuerySingleOrDefaultAsync<Session>(
            """
            SELECT id, user_id, token_hash, csrf_token_hash, created_at, expires_at, revoked_at, device_label
            FROM sessions
            WHERE id = @SessionId
            """,
            new { SessionId = sessionId }
        );
    }
}
