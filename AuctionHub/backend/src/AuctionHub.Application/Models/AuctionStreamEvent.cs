namespace AuctionHub.Application.Models;

public sealed record AuctionStreamEvent(
    Guid AuctionId,
    long Revision);

public sealed record InboxStreamEvent(string Reason);
