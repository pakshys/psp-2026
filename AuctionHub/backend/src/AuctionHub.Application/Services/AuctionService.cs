// Section 4.2, 4.3, 6.1, 7.3, 5.2

using AuctionHub.Application.Errors;
using AuctionHub.Application.Interfaces;

namespace AuctionHub.Application.Services;

public class AuctionService(IUnitOfWork uow, IAuctionRepository auctions, IUserRepository users)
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

}