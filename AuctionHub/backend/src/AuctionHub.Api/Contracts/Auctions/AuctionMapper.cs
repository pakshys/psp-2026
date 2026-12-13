using DomainAuction = global::Auction;
using DomainAuctionPriceConfig = global::AuctionPriceConfig;
using AuctionHub.Application.Models;
using DomainAuctionResult = global::AuctionResult;

namespace AuctionHub.Api.Contracts.Auctions;

// Section 18.2: maps the domain auction to the detail projection.
public static class AuctionMapper
{
    // Covers what an owner sees of a draft. Derived fields (current price, minimum bid,
    // next price change), images, watching and result are filled in by later steps.
    public static AuctionDetail ToDetail(DomainAuction auction, string sellerDisplayName, DateTimeOffset serverTime) => new()
    {
        Id = auction.Id,
        Seller = new SellerSummary { Id = auction.SellerId, DisplayName = sellerDisplayName },
        Title = auction.Title,
        Description = auction.Description,
        Category = auction.Category?.ToString(),
        // The API has its own enums with the same member names as the domain ones.
        Type = Enum.Parse<AuctionType>(auction.Type.ToString()),
        State = Enum.Parse<AuctionState>(auction.State.ToString()),
        Revision = auction.Revision,
        StartAt = auction.StartAt,
        EndAt = auction.EndAt,
        CreatedAt = auction.CreatedAt,
        Pricing = ToPricing(auction.PriceConfig),
        CurrentPriceCents = null,
        MinimumBidCents = null,
        NextPriceChangeAt = null,
        Images = [],
        IsWatching = false,
        CancellationReason = auction.CancellationReason,
        Result = null,
        ServerTime = serverTime
    };

    private static AuctionPricing ToPricing(DomainAuctionPriceConfig config) => new()
    {
        StartingPriceCents = config.StartingPriceCents,
        IncrementCents = config.IncrementCents,
        FloorPriceCents = config.FloorPriceCents,
        DecrementCents = config.DecrementCents,
        StepSeconds = config.StepSeconds,
        MinimumOfferCents = config.MinimumOfferCents
    };

    public static AuctionDetail ToDetail(AuctionView view) =>
        ToDetail(view.Auction, view.SellerDisplayName, view.ServerTime) with
        {
            State = Enum.Parse<AuctionState>(view.State.ToString()),
            CurrentPriceCents = view.CurrentPriceCents,
            MinimumBidCents = view.MinimumBidCents,
            NextPriceChangeAt = view.NextPriceChangeAt,
            IsWatching = view.IsWatching,
            Images = ToImages(view),
            Result = ToResult(view.Result),
        };

    private static AuctionResult? ToResult(DomainAuctionResult? result) => result is null ? null : new()
    {
        Outcome = Enum.Parse<AuctionOutcome>(result.Outcome.ToString()),
        WinningAmountCents = result.WinningAmountCents,
        SettledAt = result.SettledAt,
    };


    public static PublicAuctionDetail ToPublicDetail(AuctionView view) => new()
    {
        Id = view.Auction.Id,
        Seller = new SellerSummary { Id = view.Auction.SellerId, DisplayName = view.SellerDisplayName },
        Title = view.Auction.Title,
        Category = view.Auction.Category?.ToString(),
        Type = Enum.Parse<AuctionType>(view.Auction.Type.ToString()),
        State = Enum.Parse<AuctionState>(view.State.ToString()),
        Revision = view.Auction.Revision,
        StartAt = view.Auction.StartAt,
        EndAt = view.Auction.EndAt,
        CreatedAt = view.Auction.CreatedAt,
        CurrentPriceCents = view.CurrentPriceCents,
        MinimumBidCents = view.MinimumBidCents,
        NextPriceChangeAt = view.NextPriceChangeAt,
        Images = ToImages(view),
        IsWatching = view.IsWatching,
        ServerTime = view.ServerTime,
    };

    public static string ImageUrl(Guid auctionId, Guid imageId) =>
        $"/api/v1/auctions/{auctionId}/images/{imageId}";

    private static List<Image> ToImages(AuctionView v)
    {
        return v
            .Images.Select(i => new Image
            {
                Id = i.Id,
                Url = ImageUrl(v.Auction.Id, i.Id),
                Position = i.Position,
            })
            .ToList();
    }
}
