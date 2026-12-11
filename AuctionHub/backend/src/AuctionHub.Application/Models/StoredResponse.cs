namespace AuctionHub.Application.Models;

public sealed record StoredResponse(
    string Method,
    string Path,
    string RequestHash,
    int Status,
    string Body,
    DateTimeOffset ExpiresAt);
