using AuctionHub.Application.Errors;
using AuctionHub.Application.Interfaces;
using AuctionHub.Domain.Notifications;

namespace AuctionHub.Application.Services;

public record PushSubscriptionInput(string Endpoint, string P256dh, string Auth, string DeviceLabel);

public record PushUpsertResult(PushSubscription Subscription, bool Created, DateTimeOffset ServerTime);

public class PushSubscriptionService(
    IUnitOfWork uow,
    IUserRepository users,
    IPushSubscriptionRepository subscriptions
)
{
    public async Task<PushUpsertResult> AddOrUpdate(Guid userId, PushSubscriptionInput input, CancellationToken ct)
    {
        await uow.BeginAsync(ct);

        if (!await users.LockForParticipationAsync(userId, ct))
            throw new AccountBlockedException();

        var now = await uow.GetDbTimeAsync(ct);

        var candidate = new PushSubscription
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Endpoint = input.Endpoint,
            P256dh = input.P256dh,
            Auth = input.Auth,
            DeviceLabel = input.DeviceLabel,
            CreatedAt = now
        };

        if (await subscriptions.TryInsertAsync(candidate, ct))
        {
            await uow.CommitAsync(ct);
            return new PushUpsertResult(candidate, Created: true, now);
        }

        // Endpoint already registered
        var existing = await subscriptions.GetByEndpointForUpdateAsync(input.Endpoint, ct);

        if (existing.UserId != userId)
            throw new ForbiddenException(
                "This browser is registered to another account. Disable push and enable it again.");

        await subscriptions.UpdateKeysAsync(existing.Id, input.P256dh, input.Auth, ct);
        await uow.CommitAsync(ct);

        existing.P256dh = input.P256dh;
        existing.Auth = input.Auth;
        existing.DisabledAt = null;
        return new PushUpsertResult(existing, Created: false, now);
    }

    public async Task<List<PushSubscription>> ListAsync(Guid userId, CancellationToken ct)
    {
        await uow.BeginAsync(ct);
        var list = await subscriptions.ListByUserAsync(userId, ct);
        await uow.CommitAsync(ct);
        return list;
    }

    public async Task RemoveAsync(Guid userId, Guid subscriptionId, CancellationToken ct)
    {
        await uow.BeginAsync(ct);

        var existing = await subscriptions.GetByIdForUpdateAsync(subscriptionId, ct);

        if (existing is null)
        {
            await uow.CommitAsync(ct);
            return;
        }

        if (existing.UserId != userId)
        {
            throw new NotFoundException();
        }

        await subscriptions.DeleteAsync(subscriptionId, ct);
        await uow.CommitAsync(ct);
    }
}