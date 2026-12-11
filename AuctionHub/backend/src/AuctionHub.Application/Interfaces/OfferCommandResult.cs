namespace AuctionHub.Application.Interfaces;

public sealed record LegacyOfferCommandResult(
    int Status,
    string? ErrorCode,
    string? ErrorMessage,
    IReadOnlyDictionary<string, long>? ErrorDetails,
    Offer? Offer,
    long Revision,
    DateTimeOffset ServerTime)
{
    public static LegacyOfferCommandResult Accepted(Offer offer, long revision, DateTimeOffset serverTime)
        => new(Status: 201, ErrorCode: null, ErrorMessage: null, ErrorDetails: null, Offer: offer, Revision: revision, ServerTime: serverTime);

    public static LegacyOfferCommandResult Rejected(
        int status,
        string code,
        string message,
        DateTimeOffset serverTime,
        IReadOnlyDictionary<string, long>? details = null)
        => new(Status: status, ErrorCode: code, ErrorMessage: message, ErrorDetails: details, Offer: null, Revision: 0, ServerTime: serverTime);
}