using System.ComponentModel.DataAnnotations;

namespace AuctionHub.Api;

public record CreateOfferRequest
{
    [Range(typeof(long), "0", "100000000")]
    public required long AmountCents { get; init; }
}
