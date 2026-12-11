using AuctionHub.Application.Interfaces;
using AuctionHub.Application.Models;
using AuctionHub.Infrastructure.Persistence;
using Dapper;

namespace AuctionHub.Infrastructure.Repositories;

public sealed class IdempotencyStore(UnitOfWork uow) : IIdempotencyStore
{
    public async Task LockKeyAsync(Guid userId, Guid key, CancellationToken ct)
    {
        var command = new CommandDefinition(
            "SELECT pg_advisory_xact_lock(hashtextextended(@UserId::text || ':' || @Key::text, 0))",
            new { UserId = userId, Key = key },
            uow.Transaction,
            cancellationToken: ct);
        await uow.Connection.ExecuteAsync(command);
    }

    public async Task<StoredResponse?> FindAsync(Guid userId, Guid key, CancellationToken ct)
    {
        var command = new CommandDefinition(
            """
            SELECT method, path, request_hash AS RequestHash, response_status AS Status,
                   response_body::text AS Body, expires_at AS ExpiresAt
            FROM idempotency_records
            WHERE user_id = @UserId AND key = @Key
            """,
            new { UserId = userId, Key = key },
            uow.Transaction,
            cancellationToken: ct);
        return await uow.Connection.QuerySingleOrDefaultAsync<StoredResponse>(command);
    }

    public async Task SaveAsync(Guid userId, Guid key, StoredResponse response, DateTimeOffset createdAt, CancellationToken ct)
    {
        var command = new CommandDefinition(
            """
            INSERT INTO idempotency_records
                   (user_id, key, method, path, request_hash, response_status, response_body, created_at, expires_at)
            VALUES (@UserId, @Key, @Method, @Path, @RequestHash, @Status, CAST(@Body AS jsonb), @CreatedAt, @ExpiresAt)
            ON CONFLICT (user_id, key) DO UPDATE SET
                method = EXCLUDED.method,
                path = EXCLUDED.path,
                request_hash = EXCLUDED.request_hash,
                response_status = EXCLUDED.response_status,
                response_body = EXCLUDED.response_body,
                created_at = EXCLUDED.created_at,
                expires_at = EXCLUDED.expires_at
            """,
            new
            {
                UserId = userId,
                Key = key,
                response.Method,
                response.Path,
                response.RequestHash,
                response.Status,
                response.Body,
                CreatedAt = createdAt,
                response.ExpiresAt
            },
            uow.Transaction,
            cancellationToken: ct);
        await uow.Connection.ExecuteAsync(command);
    }
}
