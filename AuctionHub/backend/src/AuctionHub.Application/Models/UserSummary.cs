using AuctionHub.Domain.Accounts;

namespace AuctionHub.Application.Models;

public record UserSummary(
    Guid Id,
    string Email,
    string DisplayName,
    Role Role,
    DateTimeOffset? BlockedAt,
    DateTimeOffset CreatedAt
);