namespace AuctionHub.Application.Errors;

public class AppException(
    string code,
    string message,
    Dictionary<string, string>? details = null)
    : Exception(message)
{
    public string Code { get; } = code;
    public Dictionary<string, string>? Details { get; } = details;
}