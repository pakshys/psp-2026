namespace AuctionHub.Application.Models;

public sealed record AuctionStreamEvent(
    Guid AuctionId,
    int Revision);

public sealed record InboxStreamEvent(string Reason);
