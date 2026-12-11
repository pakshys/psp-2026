namespace AuctionHub.Application.Interfaces;

public sealed record LegacyStoredResponse(
    string Method,
    string Path,
    string RequestHash,
    int Status,
    string Body,
    DateTimeOffset ExpiresAt);