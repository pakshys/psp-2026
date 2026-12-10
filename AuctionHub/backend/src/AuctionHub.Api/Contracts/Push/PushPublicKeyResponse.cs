using System.ComponentModel.DataAnnotations;

namespace AuctionHub.Api;

public record PushPublicKeyResponse
{
    public required string PublicKey { get; init; }

    public required DateTimeOffset ServerTime { get; init; }
}
