namespace AuctionHub.Domain.Moderation;

public record AuditAction
{
    public required Guid Id { get; init; }
    public Guid? ActorId { get; init; }
    public Guid? AuctionId { get; init; }
    public Guid? TargetUserId { get; init; }
    public required AuditActionType Action { get; init; }
    public string? Reason { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
}