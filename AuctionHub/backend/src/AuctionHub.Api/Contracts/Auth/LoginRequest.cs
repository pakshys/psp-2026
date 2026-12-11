namespace AuctionHub.Api.Contracts.Auth;

public record LoginRequest
{
    public string? Email { get; init; }
    public string? Password { get; init; }

    public override string ToString() => "LoginRequest";
}