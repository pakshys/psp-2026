using System.ComponentModel.DataAnnotations;

namespace AuctionHub.Api.Contracts.Offers;

public record CreateOfferRequest
{
    [Range(typeof(long), "1", "100000000")]
    public required long AmountCents { get; init; }
}
