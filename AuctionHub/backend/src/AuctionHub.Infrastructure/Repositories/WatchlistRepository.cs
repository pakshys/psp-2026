using AuctionHub.Application.Interfaces;
using AuctionHub.Infrastructure.Persistence;
using Dapper;

namespace AuctionHub.Infrastructure.Repositories;

public class WatchlistRepository(UnitOfWork uow) : IWatchlistRepository
{
    public async Task AddAsync(Guid userId, Guid auctionId, CancellationToken ct)
    {
        await uow.Connection.ExecuteAsync(
            new CommandDefinition(
                """
                INSERT INTO watches (user_id, auction_id)
                VALUES (@userId, @auctionId)
                ON CONFLICT (user_id, auction_id) DO NOTHING
                """,
                new { userId, auctionId },
                transaction: uow.Transaction,
                cancellationToken: ct
            )
        );
    }

    public async Task RemoveAsync(Guid userId, Guid auctionId, CancellationToken ct)
    {
        await uow.Connection.ExecuteAsync(
            new CommandDefinition(
                """
                DELETE FROM watches
                WHERE user_id = @userId AND
                      auction_id = @auctionId
                """,
                new { userId, auctionId },
                transaction: uow.Transaction,
                cancellationToken: ct
            )
        );
    }
}
