namespace AuctionHub.Api.Contracts.Auth;

public record RegisterRequest
{
    public string? Email { get; init; }
    public string? DisplayName { get; init; }
    public string? Password { get; init; }

    public override string ToString() => "RegisterRequest";
}