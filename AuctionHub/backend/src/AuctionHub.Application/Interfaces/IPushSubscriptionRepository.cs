using AuctionHub.Domain.Notifications;

namespace AuctionHub.Application.Interfaces;

public interface IPushSubscriptionRepository
{
    // Returns false if it already exists
    Task<bool> TryInsertAsync(PushSubscription subscription, CancellationToken ct);
    Task<PushSubscription> GetByEndpointForUpdateAsync(string endpoint, CancellationToken ct);
    Task<PushSubscription?> GetByIdForUpdateAsync(Guid id, CancellationToken ct);
    Task UpdateKeysAsync(Guid id, string p256dh, string auth, CancellationToken ct);
    Task<List<PushSubscription>> ListByUserAsync(Guid userId, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
    Task DeleteAllByUserAsync(Guid userId, CancellationToken ct);
}
