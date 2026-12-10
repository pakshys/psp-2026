using System.ComponentModel.DataAnnotations;

namespace AuctionHub.Api;

public record RegisterRequest
{
    [Required, EmailAddress]
    public required string Email { get; init; }

    [Required]
    public required string DisplayName { get; init; }

    [Required]
    [DataType(DataType.Password)]
    public required string Password { get; init; }
}