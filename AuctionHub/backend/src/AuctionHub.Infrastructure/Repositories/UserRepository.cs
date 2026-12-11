using AuctionHub.Application.Interfaces;
using AuctionHub.Domain.Accounts;
using Dapper;
using Npgsql;

namespace AuctionHub.Infrastructure.Repositories;

public class UserRepository(NpgsqlDataSource db) : IUserRepository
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

    public async Task<bool> BlockAsync(Guid id, DateTimeOffset now)
    {
        await using var connection = await db.OpenConnectionAsync();

        var rowsAffected = await connection.ExecuteAsync(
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
            }
        );

        return rowsAffected == 1;
    }

    public async Task<bool> UnblockAsync(Guid id)
    {
        await using var connection = await db.OpenConnectionAsync();

        var rowsAffected = await connection.ExecuteAsync(
            """
            UPDATE users
            SET blocked_at = null
            WHERE id = @Id
                AND blocked_at IS NOT NULL
            """,
            new
            { Id = id }
        );

        return rowsAffected == 1;
    }

    public async Task<List<User>> GetAllAsync()
    {
        await using var connection = await db.OpenConnectionAsync();

        var result = await connection.QueryAsync<User>(
            """
            SELECT id, email, display_name, password_hash, role, blocked_at, created_at
            FROM users
            """
        );

        return result.ToList();
    }
}