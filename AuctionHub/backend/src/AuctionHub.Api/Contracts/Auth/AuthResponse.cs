namespace AuctionHub.Api.Contracts.Auth;

public record AuthResponse
{
    public required UserDto User { get; init; }
    public required string CsrfToken { get; init; }
    public required DateTimeOffset ServerTime { get; init; }
}