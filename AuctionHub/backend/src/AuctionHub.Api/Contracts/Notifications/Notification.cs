using System.ComponentModel.DataAnnotations;

namespace AuctionHub.Api;

public record Notification
{
    public required Guid Id { get; init; }

    [Required]
    public required string Type { get; init; }

    public Guid? AuctionId { get; init; }

    [Required]
    public required string Title { get; init; }

    [Required]
    public required string Body { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? ReadAt { get; init; }
}
