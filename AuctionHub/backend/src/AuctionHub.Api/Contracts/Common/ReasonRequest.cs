using System.ComponentModel.DataAnnotations;

namespace AuctionHub.Api;

public record ReasonRequest
{
    [Required, MinLength(10), MaxLength(500)]
    public required string Reason { get; init; }
}
