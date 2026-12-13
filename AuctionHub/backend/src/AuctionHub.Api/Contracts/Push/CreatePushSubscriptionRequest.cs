using System.ComponentModel.DataAnnotations;

namespace AuctionHub.Api;

public record PushKeys
{
    [Required]
    public required string P256dh { get; init; }

    [Required]
    public required string Auth { get; init; }
}

public record CreatePushSubscriptionRequest
{
    [Required, Url, StringLength(2048), RegularExpression("^https://.+$")]
    public required string Endpoint { get; init; }

    public required PushKeys Keys { get; init; }

    [Required]
    public required string DeviceLabel { get; init; }
}
