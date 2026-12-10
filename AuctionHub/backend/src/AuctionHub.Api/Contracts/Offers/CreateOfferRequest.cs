using System.ComponentModel.DataAnnotations;

namespace AuctionHub.Api;

public record CreateOfferRequest
{
    [Range(0, int.MaxValue)]
    public required int AmountCents { get; init; }
}
