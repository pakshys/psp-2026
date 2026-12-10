using System.ComponentModel.DataAnnotations;

namespace AuctionHub.Api;

public record SessionResponse
{
    public required Guid Id { get; init; }

    [Required]
    public required string DeviceLabel { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset ExpiresAt { get; init; }

    public required bool IsCurrent { get; init; }
}

public record SessionList
{
    public string? NextCursor { get; init; }

    public required DateTimeOffset ServerTime { get; init; }

    public required IReadOnlyList<SessionResponse> Items { get; init; }
}
