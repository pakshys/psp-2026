using AuctionHub.Application.Models;

namespace AuctionHub.Application.Interfaces;

public interface IIdempotencyStore
{
    Task LockKeyAsync(Guid userId, Guid key, CancellationToken ct);
    Task<StoredResponse?> FindAsync(Guid userId, Guid key, CancellationToken ct);
    Task SaveAsync(Guid userId, Guid key, StoredResponse response, DateTimeOffset createdAt, CancellationToken ct);
}