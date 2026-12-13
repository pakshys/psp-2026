namespace AuctionHub.Application.Interfaces;

public interface IWatchlistRepository
{
    Task AddAsync(Guid userId, Guid auctionId, CancellationToken ct);
    Task RemoveAsync(Guid userId, Guid auctionId, CancellationToken ct);
}
