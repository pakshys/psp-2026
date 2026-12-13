using System.Net.ServerSentEvents;
using AuctionHub.Application.Models;

namespace AuctionHub.Application.Interfaces;

public interface IEventStreamService
{
    void PublishAuctionUpdated(Guid auctionId, int revision);
    IAsyncEnumerable<SseItem<AuctionStreamEvent>> SubscribeAsync(CancellationToken ct);
}
