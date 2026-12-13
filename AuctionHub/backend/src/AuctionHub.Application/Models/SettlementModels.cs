namespace AuctionHub.Application.Models;

public sealed record PurchaseCommandResult(
    int Status,
    string? ErrorCode,
    string? ErrorMessage,
    IReadOnlyDictionary<string, long>? ErrorDetails,
    Offer? Offer,
    long Revision,
    AuctionResult? Result,
    DateTimeOffset ServerTime)
{
    public static PurchaseCommandResult Accepted(Offer offer, long revision, AuctionResult result, DateTimeOffset serverTime)
        => new(201, null, null, null, offer, revision, result, serverTime);

    public static PurchaseCommandResult Rejected(
        int status,
        string code,
        string message,
        DateTimeOffset serverTime,
        IReadOnlyDictionary<string, long>? details = null)
        => new(status, code, message, details, null, 0, null, serverTime);
}

public sealed record AuctionResultView(bool Found, AuctionResult? Result, DateTimeOffset ServerTime);

public sealed record CounterpartView(
    bool Found,
    bool Authorized,
    AuctionHub.Domain.Accounts.User? Counterpart,
    DateTimeOffset ServerTime)
{
    public CounterpartStatus Status { get; init; } = CounterpartStatus.Missing;
}

public enum CounterpartStatus
{
    Missing,
    NotSettled,
    Unauthorized,
    Ready
}
