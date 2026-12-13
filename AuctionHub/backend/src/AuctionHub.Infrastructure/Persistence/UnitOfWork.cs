using Npgsql;
using Dapper;

using AuctionHub.Application.Interfaces;

namespace AuctionHub.Infrastructure.Persistence;
public class UnitOfWork(NpgsqlDataSource db) : IUnitOfWork, IAsyncDisposable
{
    private NpgsqlConnection? connection;
    private NpgsqlTransaction? transaction;
    private bool committed;
    private bool disposed;
    public async Task BeginAsync(CancellationToken ct = default)
    {
        if (transaction is not null)
        {
            throw new InvalidOperationException("There already is a operation started");
        }
        connection = await db.OpenConnectionAsync(ct);
        transaction = await connection.BeginTransactionAsync(ct); 
    }

    public async Task CommitAsync(CancellationToken ct = default)
    {
        if (transaction is null || committed)
        {
            throw new InvalidOperationException("The transaction is not active");
        }
        await transaction.CommitAsync(ct);
        committed = true;
    }

    public async ValueTask DisposeAsync()
    {
        if (disposed) return;
        disposed = true;

        if (transaction is not null)
        {
            if (!committed)
            {
                await transaction.RollbackAsync();
            }
            await transaction.DisposeAsync();
        }
        if (connection is not null)
        {
            await connection.DisposeAsync();
        }
    }

    public async Task<DateTimeOffset> GetDbTimeAsync(CancellationToken ct = default)
    {
        if (transaction is null || connection is null)
        {
            throw new InvalidOperationException("The transaction is not active");
        }

        var command = new CommandDefinition(
            "SELECT clock_timestamp() AT TIME ZONE 'UTC'",
            transaction: transaction,
            cancellationToken: ct);

        var utc = await connection.QuerySingleAsync<DateTime>(command);
        return new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc));
    }
    public NpgsqlConnection Connection =>
        connection ?? throw new InvalidOperationException("The connection is not established");
    public NpgsqlTransaction Transaction =>
        transaction ?? throw new InvalidOperationException("Transaction is not started");
    
}