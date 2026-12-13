using AuctionHub.Application.Models;

namespace AuctionHub.Application.Interfaces;

public interface IAuctionRepository
{
    Task<AuctionSnapshot?> GetAsync(Guid auctionId, CancellationToken ct);
    Task<AuctionSnapshot?> GetForUpdateAsync(Guid auctionId, CancellationToken ct);
    Task<Auction?> GetAuctionForUpdateAsync(Guid auctionId, CancellationToken ct);
    Task<AuctionPriceConfig?> GetPriceConfigAsync(Guid auctionId, CancellationToken ct);
    Task InsertAsync(Auction auction);
    Task UpdateDraftAsync(Auction auction, CancellationToken ct);
    Task MarkPublishedAsync(Auction auction, CancellationToken ct);
    Task DeleteDraftAsync(Guid auctionId, CancellationToken ct);
    Task MarkCancelledAsync(Auction auction, CancellationToken ct);
    Task<Auction?> GetAuctionAsync(Guid auctionId, CancellationToken ct);
    Task<long?> GetHighestOfferAmountAsync(Guid auctionId, CancellationToken ct);
    Task<bool> IsWatchingAsync(Guid userId, Guid auctionId, CancellationToken ct);
    Task<AuctionResult?> GetResultAsync(Guid auctionId, CancellationToken ct);
    Task<List<(Auction Auction, string SellerDisplayName)>> ListPublicAsync(AuctionListQuery query, DateTimeOffset now, CancellationToken ct);
    Task<AuctionResult?> GetSettlementResultAsync(Guid auctionId, CancellationToken ct);
    Task SettlePurchaseAsync(AuctionResult result, long revision, DateTimeOffset now, CancellationToken ct);
}
