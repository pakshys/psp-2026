using System.ComponentModel.DataAnnotations;

namespace AuctionHub.Api;

public record LoginRequest
{
    [Required, EmailAddress]
    public required string Email { get; init; }

    [Required]
    [DataType(DataType.Password)]
    public required string Password { get; init; }
}