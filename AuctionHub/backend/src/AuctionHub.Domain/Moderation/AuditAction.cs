namespace AuctionHub.Domain.Moderation;

public record AuditAction
(
    Guid Id,
    Guid? ActorId,
    Guid? AuctionId,
    Guid? TargetUserId,
    AuditActionType Action,
    string? Reason,
    DateTimeOffset CreatedAt
);