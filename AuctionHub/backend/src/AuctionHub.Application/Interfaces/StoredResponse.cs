namespace AuctionHub.Application.Interfaces;

public sealed record StoredResponse(
    string Method, 
    string Path, 
    string RequestHash, 
    int Status, 
    string Body, 
    DateTimeOffset ExpiresAt);