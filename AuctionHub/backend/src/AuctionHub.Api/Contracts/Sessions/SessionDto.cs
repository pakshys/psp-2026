using AuctionHub.Domain.Accounts;

namespace AuctionHub.Api.Contracts.Sessions;

public record SessionDto
{
    public required Guid Id { get; init; }
    public required string DeviceLabel { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }
    public required bool IsCurrent { get; init; }

    public static SessionDto From(Session s, Guid currentSessionId) => new()
    {
        Id = s.Id,
        DeviceLabel = s.DeviceLabel,
        CreatedAt = s.CreatedAt,
        ExpiresAt = s.ExpiresAt,
        IsCurrent = s.Id == currentSessionId
    };
}