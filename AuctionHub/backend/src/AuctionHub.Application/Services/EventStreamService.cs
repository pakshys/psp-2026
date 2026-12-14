using System.Collections.Concurrent;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using AuctionHub.Application.Interfaces;
using AuctionHub.Application.Models;

namespace AuctionHub.Application.Services;

public sealed class EventStreamService : IEventStreamService
{
    private sealed record Subscriber(
        Guid Id,
        Guid UserId,
        HashSet<Guid>? AuctionFilter,
        Channel<SseItem<object>> Channel);

    private readonly ConcurrentDictionary<Guid, Subscriber> subscribers = new();

    public void PublishAuctionUpdated(Guid auctionId, long revision)
    {
        var item = new SseItem<object>(
            new AuctionStreamEvent(auctionId, revision),
            eventType: "auction.updated")
        {
            ReconnectionInterval = TimeSpan.FromSeconds(5)
        };

        foreach (var sub in subscribers.Values)
        {
            if (sub.AuctionFilter is null || sub.AuctionFilter.Count == 0 || sub.AuctionFilter.Contains(auctionId))
            {
                sub.Channel.Writer.TryWrite(item);
            }
        }
    }

    public void PublishInboxUpdated(Guid userId, string reason)
    {
        var item = new SseItem<object>(
            new InboxStreamEvent(reason),
            eventType: "inbox.updated")
        {
            ReconnectionInterval = TimeSpan.FromSeconds(5)
        };

        foreach (var sub in subscribers.Values.Where(s => s.UserId == userId))
        {
            sub.Channel.Writer.TryWrite(item);
        }
    }

    public async IAsyncEnumerable<SseItem<object>> SubscribeAsync(
        Guid userId,
        IReadOnlyCollection<Guid>? auctionIds,
        [EnumeratorCancellation] CancellationToken ct)
    {
        var id = Guid.NewGuid();
        var filter = auctionIds is { Count: > 0 } ? auctionIds.ToHashSet() : null;
        var channel = Channel.CreateUnbounded<SseItem<object>>(
            new UnboundedChannelOptions { SingleReader = true });

        subscribers[id] = new Subscriber(id, userId, filter, channel);

        try
        {
            yield return new SseItem<object>(
                new { reason = "CONNECTED" },
                eventType: "sync.required")
            {
                ReconnectionInterval = TimeSpan.FromSeconds(5)
            };

            while (!ct.IsCancellationRequested)
            {
                SseItem<object>? item = null;
                var shouldSendHeartbeat = false;

                try
                {
                    var readTask = channel.Reader.ReadAsync(ct).AsTask();
                    var heartbeatTask = Task.Delay(TimeSpan.FromSeconds(15), ct);
                    var completed = await Task.WhenAny(readTask, heartbeatTask);

                    if (completed == readTask)
                    {
                        item = await readTask;
                    }
                    else
                    {
                        await heartbeatTask;
                        shouldSendHeartbeat = true;
                    }
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    yield break;
                }

                if (item is not null)
                {
                    yield return item.Value;
                }
                else if (shouldSendHeartbeat)
                {
                    yield return new SseItem<object>(new { }, eventType: "heartbeat");
                }
            }
        }
        finally
        {
            if (subscribers.TryRemove(id, out var removed))
            {
                removed.Channel.Writer.TryComplete();
            }
        }
    }
}
