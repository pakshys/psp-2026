namespace AuctionHub.Application.Interfaces;

public interface IOfferRepository
{
    Task SaveAcceptedAsync(Offer offer, long revision, string? bidAcceptedPayload, CancellationToken ct);
    Task<List<Offer>> ListByAuctionAsync(Guid auctionId, CancellationToken ct);
    Task<Offer?> GetLatestByBidderAsync(Guid auctionId, Guid bidderId, CancellationToken ct);
    Task<List<Offer>> ListPageAsync(Guid auctionId, long? beforeSequence, int take, CancellationToken ct);
}