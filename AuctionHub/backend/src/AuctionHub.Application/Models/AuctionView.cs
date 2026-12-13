namespace AuctionHub.Application.Models;

public sealed record AuctionView(
    Auction Auction,
    string SellerDisplayName,
    EffectiveAuctionState State,
    long? CurrentPriceCents,
    long? MinimumBidCents,
    DateTimeOffset? NextPriceChangeAt,
    bool IsWatching,
    AuctionResult? Result,
    IReadOnlyList<AuctionImage> Images,
    DateTimeOffset ServerTime);
