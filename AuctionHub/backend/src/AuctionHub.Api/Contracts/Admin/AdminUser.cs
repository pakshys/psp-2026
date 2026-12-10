using System.ComponentModel.DataAnnotations;

namespace AuctionHub.Api;

public record AdminUser
{
    public required Guid Id { get; init; }

    [Required, EmailAddress]
    public required string Email { get; init; }

    [Required]
    public required string DisplayName { get; init; }

    public required UserRole Role { get; init; }

    public DateTimeOffset? BlockedAt { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }
}
