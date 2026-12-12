// Section 7.1, 8.2, 5.3, 18.2

using AuctionHub.Application.Errors;
using AuctionHub.Application.Interfaces;
using AuctionHub.Application.Models;

namespace AuctionHub.Application.Services;

public sealed class AuctionQueryService(IUnitOfWork uow, IAuctionRepository auctions, IUserRepository users)
{
    public async Task<AuctionView> GetDetailAsync(Guid auctionId, Guid? viewerId, CancellationToken ct = default)
    {
        await uow.BeginAsync(ct);
        var now = await uow.GetDbTimeAsync(ct);

        var auction = await auctions.GetAuctionAsync(auctionId, ct) ?? throw new NotFoundException();

        if (auction.State == AuctionState.DRAFT && auction.SellerId != viewerId)
            throw new NotFoundException();

        var seller = await users.GetByIdAsync(auction.SellerId) ?? throw new NotFoundException();
        var state = auction.EffectiveState(now);
        var (current, minimum, next) = await ComputePricesAsync(auction, state, now, ct);

        bool watching = viewerId is { } v && await auctions.IsWatchingAsync(v, auction.Id, ct);
        AuctionResult? result = auction.State == AuctionState.ENDED
            ? await auctions.GetResultAsync(auction.Id, ct)
            : null;

        await uow.CommitAsync(ct);

        return new AuctionView(auction, seller.DisplayName, state, current, minimum, next, watching, result, now);
    }

    private async Task<(long? Current, long? Minimum, DateTimeOffset? Next)> ComputePricesAsync(
        Auction auction, EffectiveAuctionState state, DateTimeOffset now, CancellationToken ct)
    {
        var cfg = auction.PriceConfig;

        switch (auction.Type)
        {
            case AuctionType.ASCENDING:
            {
                if (cfg.StartingPriceCents is null) return (null, null, null);
                var highest = await auctions.GetHighestOfferAmountAsync(auction.Id, ct);
                return highest is null
                    ? (cfg.StartingPriceCents, cfg.StartingPriceCents, null)
                    : (highest, highest + cfg.IncrementCents, null);
            }

            case AuctionType.DESCENDING:
            {
                if (state != EffectiveAuctionState.ACTIVE) return (null, null, null);

                var startAt = auction.StartAt!.Value;
                var price = new DescendingPolicy().CurrentPriceCents(cfg, startAt, now);

                DateTimeOffset? nextChange = null;
                if (price > cfg.FloorPriceCents)
                {
                    long step = cfg.StepSeconds!.Value;
                    long elapsed = (long)(now - startAt).TotalSeconds;
                    nextChange = startAt.AddSeconds((elapsed / step + 1) * step);
                }
                return (price, null, nextChange);
            }

            default:
                return (null, null, null);
        }
    }
}