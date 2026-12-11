<<<<<<< HEAD
using AuctionHub.Application.Models;

=======
>>>>>>> boss
namespace AuctionHub.Application.Interfaces;

public interface IAuctionRepository
{
<<<<<<< HEAD
    Task<AuctionSnapshot?> GetAsync(Guid auctionId, CancellationToken ct);
    Task<AuctionSnapshot?> GetForUpdateAsync(Guid auctionId, CancellationToken ct);
    Task<AuctionPriceConfig?> GetPriceConfigAsync(Guid auctionId, CancellationToken ct);
=======
    Task InsertAsync(Auction auction);
>>>>>>> boss
}