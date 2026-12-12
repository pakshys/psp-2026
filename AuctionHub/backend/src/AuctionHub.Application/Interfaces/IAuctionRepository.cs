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
    Task<AuctionResult?> GetResultAsync(Guid auctionId, CancellationToken ct);
    Task SettlePurchaseAsync(AuctionResult result, long revision, DateTimeOffset now, CancellationToken ct);
}