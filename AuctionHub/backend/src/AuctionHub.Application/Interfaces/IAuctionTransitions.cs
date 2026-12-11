using AuctionHub.Application.Models;

namespace AuctionHub.Application.Interfaces;

public interface IAuctionTransitions
{
    Task<AuctionSnapshot> ApplyDueAsync(AuctionSnapshot auction, DateTimeOffset now, CancellationToken ct);
}