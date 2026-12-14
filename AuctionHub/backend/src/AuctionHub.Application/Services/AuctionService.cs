// Section 4.2, 4.3, 6.1, 7.3, 5.2

using AuctionHub.Application.Errors;
using AuctionHub.Application.Interfaces;
using AuctionHub.Application.Models;
using AuctionHub.Domain.Accounts;

namespace AuctionHub.Application.Services;

public class AuctionService(
    IUnitOfWork uow,
    IAuctionRepository auctions,
    IUserRepository users,
    IImageRepository images,
    IImageStorage storage,
    IAuctionTransitions transitions,
    IEnumerable<IAuctionPolicy> policies,
    IEventStreamService eventStream
)
{
    public async Task<Auction> CreateDraftAsync
    (
        Guid sellerId,
        AuctionType type,
        string? title,
        string? description,
        AuctionCategory? category,
        DateTimeOffset? startAt,
        DateTimeOffset? endAt,
        AuctionPriceConfig pricing,
        CancellationToken ct)
    {
        await uow.BeginAsync(ct);
        if (!await users.LockForParticipationAsync(sellerId, ct))
        {
            throw new AccountBlockedException();
        }
        var now = await uow.GetDbTimeAsync(ct);
        Auction auction = Auction.CreateDraft(sellerId, type, now);
        AuctionErrors.ThrowIfError(auction.UpdateDraft(title, description, category, startAt, endAt, pricing, now));
        await auctions.InsertAsync(auction);
        await uow.CommitAsync(ct);
        return auction;
    }

    public async Task<Auction> UpdateDraftAsync(Guid auctionId, Guid userId, DraftPatch patch, CancellationToken ct)
    {
        await uow.BeginAsync(ct);

        if (!await users.LockForParticipationAsync(userId, ct))
        {
            throw new AccountBlockedException();
        }
        Auction auction = await LoadOwnedForUpdateAsync(auctionId, userId, ct);
        var now = await uow.GetDbTimeAsync(ct);

        AuctionPriceConfig pricing = patch.Pricing.IsSet
            ? patch.Pricing.Value ?? new AuctionPriceConfig()
            : auction.PriceConfig;

        AuctionErrors.ThrowIfError(auction.UpdateDraft(
            patch.Title.Or(auction.Title),
            patch.Description.Or(auction.Description),
            patch.Category.Or(auction.Category),
            patch.StartAt.Or(auction.StartAt),
            patch.EndAt.Or(auction.EndAt),
            pricing,
            now));

        await auctions.UpdateDraftAsync(auction, ct);
        await uow.CommitAsync(ct);
        return auction;
    }

    private async Task<Auction> LoadOwnedForUpdateAsync(Guid auctionId, Guid userId, CancellationToken ct)
    {
        Auction? auction = await auctions.GetAuctionForUpdateAsync(auctionId, ct);

        if (auction is null)
        {
            throw new NotFoundException();
        }
        if (auction.SellerId != userId && auction.State == AuctionState.DRAFT)
        {
            throw new NotFoundException();
        }
        if (auction.SellerId != userId)
        {
            throw new ForbiddenException();
        }
        return auction;
    }

    public async Task<Auction> PublishAsync(Guid auctionId, Guid userId, CancellationToken ct)
    {
        await uow.BeginAsync(ct);
        if (!await users.LockForParticipationAsync(userId, ct))
            throw new AccountBlockedException();

        Auction auction = await LoadOwnedForUpdateAsync(auctionId, userId, ct);
        var now = await uow.GetDbTimeAsync(ct);

        IAuctionPolicy policy = policies.First(p => p.Type == auction.Type);
        AuctionErrors.ThrowIfErrors(auction.Publish(now, policy));

        await auctions.MarkPublishedAsync(auction, ct);
        await uow.CommitAsync(ct);
        return auction;
    }

    public async Task DeleteDraftAsync(Guid auctionId, Guid userId, CancellationToken ct)
    {
        await uow.BeginAsync(ct);
        if (!await users.LockForParticipationAsync(userId, ct))
        {
            throw new AccountBlockedException();
        }

        Auction auction = await LoadOwnedForUpdateAsync(auctionId, userId, ct);
        AuctionErrors.ThrowIfError(auction.EnsureDeletable());

        var keys = await images.GetKeysAsync(auction.Id, ct);

        await auctions.DeleteDraftAsync(auction.Id, ct);
        await uow.CommitAsync(ct);

        foreach (var key in keys)
            await storage.DeleteAsync(key, ct);
    }

    public async Task<Auction> CancelAsync(Guid auctionId, Guid userId, string? reason, CancellationToken ct)
    {
        await uow.BeginAsync(ct);

        if (!await users.LockForParticipationAsync(userId, ct))
            throw new AccountBlockedException();
        var user = await users.GetByIdAsync(userId) ?? throw new UnauthenticatedException();

        var snapshot = await auctions.GetForUpdateAsync(auctionId, ct) ?? throw new NotFoundException();
        var now = await uow.GetDbTimeAsync(ct);

        await transitions.ApplyDueAsync(snapshot, now, ct);

        Auction auction = (await auctions.GetAuctionForUpdateAsync(auctionId, ct))!;

        if (auction.State == AuctionState.DRAFT && auction.SellerId != userId)
            throw new NotFoundException();

        AuctionError? error = user.Role == Role.ADMIN
            ? auction.CancelByAdmin(userId, reason, now)
            : auction.CancelBySeller(userId, reason, now);
        AuctionErrors.ThrowIfError(error);

        await auctions.MarkCancelledAsync(auction, ct);
        await uow.CommitAsync(ct);
        eventStream.PublishAuctionUpdated(auction.Id, auction.Revision);
        return auction;
    }

}
