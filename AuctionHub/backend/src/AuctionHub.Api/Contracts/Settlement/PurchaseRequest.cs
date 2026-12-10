using System.ComponentModel.DataAnnotations;

namespace AuctionHub.Api;

public record PurchaseRequest
{
    [Range(0, int.MaxValue)]
    public required int ExpectedPriceCents { get; init; }
}
