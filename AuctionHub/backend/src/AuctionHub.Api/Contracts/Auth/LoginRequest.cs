using System.ComponentModel.DataAnnotations;

namespace AuctionHub.Api;

public record LoginRequest
(
    [Required]
    public required string Email { get; init; }

    [Required]
    public required string Password { get; init; }
)