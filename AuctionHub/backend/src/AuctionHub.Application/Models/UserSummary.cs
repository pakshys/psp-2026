using AuctionHub.Domain.Accounts;

namespace AuctionHub.Application.Models;

public record UserSummary
{
    public required Guid Id { get; init; }
    public required string Email { get; init; }
    public required string DisplayName { get; init; }
    public required Role Role { get; init; }
    public DateTimeOffset? BlockedAt { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
}