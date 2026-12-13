using System.Net.ServerSentEvents;
using AuctionHub.Application.Models;

namespace AuctionHub.Application.Interfaces;

public interface IEventStreamService
{
    void PublishAuctionUpdated(Guid auctionId, long revision);
    void PublishInboxUpdated(Guid userId, string reason);

    IAsyncEnumerable<SseItem<object>> SubscribeAsync(
        Guid userId,
        IReadOnlyCollection<Guid>? auctionIds,
        CancellationToken ct);
}
