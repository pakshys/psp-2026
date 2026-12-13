using AuctionHub.Domain.Notifications;

namespace AuctionHub.Application.Interfaces;

public interface IPushSubscriptionRepository
{
    // Returns false if it already exists
    Task<bool> TryInsertAsync(PushSubscription subscription, CancellationToken ct);
    Task<PushSubscription> GetByEndpointForUpdateAsync(string endpoint, CancellationToken ct);
    Task UpdateKeysAndEnableAsync(Guid id, string p256dh, string auth, CancellationToken ct);
    Task<List<PushSubscription>> ListByUserAsync(Guid userId, CancellationToken ct);
}