using AuctionHub.Domain.Moderation;

namespace AuctionHub.Api.Contracts.Admin;

public record AuditRecord
{
    public required Guid Id { get; init; }
    public Guid? ActorId { get; init; }
    public Guid? AuctionId { get; init; }
    public Guid? TargetUserId { get; init; }
    public required AuditActionType Action { get; init; }
    public string? Reason { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }

    public static AuditRecord From(AuditAction action) => new()
    {
        Id = action.Id,
        ActorId = action.ActorId,
        AuctionId = action.AuctionId,
        TargetUserId = action.TargetUserId,
        Action = action.Action,
        Reason = action.Reason,
        CreatedAt = action.CreatedAt
    };
}