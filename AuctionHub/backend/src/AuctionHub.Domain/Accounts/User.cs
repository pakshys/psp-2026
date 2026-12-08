namespace AuctionHub.Domain.Accounts;

public class User
{
    public required Guid Id { get; init; }
    public required string Email { get; init; }
    public required string DisplayName { get; init; }
    public required string PasswordHash { get; init; }
    public required Role Role { get; init; }
    public DateTimeOffset? BlockedAt { get; set; }
    public required DateTimeOffset CreatedAt { get; init; }
}