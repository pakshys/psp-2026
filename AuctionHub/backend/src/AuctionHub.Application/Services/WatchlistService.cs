using AuctionHub.Application.Errors;
using AuctionHub.Application.Interfaces;

namespace AuctionHub.Application.Services;

public class WatchlistService(
    IUnitOfWork uow,
    IUserRepository users,
    IAuctionRepository auctions,
    IWatchlistRepository watchlist
)
{
    public async Task AddAsync(Guid userId, Guid auctionId, CancellationToken ct)
    {
        await uow.BeginAsync(ct);

        if (!await users.LockForParticipationAsync(userId, ct))
            throw new AccountBlockedException();

        var auction = await auctions.GetAuctionAsync(auctionId, ct);
        if (auction is null || auction.State == AuctionState.DRAFT)
            throw new NotFoundException();

        if (auction.SellerId == userId)
            throw new ForbiddenException("You cannot watch your own auction.");

        var state = auction.EffectiveState(await uow.GetDbTimeAsync(ct));
        if (state is not (EffectiveAuctionState.SCHEDULED or EffectiveAuctionState.ACTIVE))
            throw new InvalidStateException("Only scheduled or active auctions can be watched.");

        await watchlist.AddAsync(userId, auctionId, ct);
        await uow.CommitAsync(ct);
    }

    public async Task RemoveAsync(Guid userId, Guid auctionId, CancellationToken ct)
    {
        await uow.BeginAsync(ct);
        await watchlist.RemoveAsync(userId, auctionId, ct);
        await uow.CommitAsync(ct);
    }
}
