using System.ComponentModel.DataAnnotations;

namespace AuctionHub.Api;

public record PushSubscriptionCreated
{
    public required Guid Id { get; init; }

    [Required]
    public required string DeviceLabel { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset ServerTime { get; init; }
}
