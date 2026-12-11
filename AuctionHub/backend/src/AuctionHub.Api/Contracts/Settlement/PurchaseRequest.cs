using System.ComponentModel.DataAnnotations;

namespace AuctionHub.Api;

public record PurchaseRequest
{
    [Range(typeof(long), "0", "100000000")]
    public required long ExpectedPriceCents { get; init; }
}
