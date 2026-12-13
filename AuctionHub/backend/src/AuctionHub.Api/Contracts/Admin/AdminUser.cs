using AuctionHub.Application.Models;
using AuctionHub.Domain.Accounts;

namespace AuctionHub.Api.Contracts.Admin;

public record AdminUser
{
    public required Guid Id { get; init; }
    public required string Email { get; init; }
    public required string DisplayName { get; init; }
    public required Role Role { get; init; }
    public DateTimeOffset? BlockedAt { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }

    public static AdminUser From(UserSummary user) => new()
    {
        Id = user.Id,
        Email = user.Email,
        DisplayName = user.DisplayName,
        Role = user.Role,
        BlockedAt = user.BlockedAt,
        CreatedAt = user.CreatedAt
    };
}
