using System.Text.Json.Serialization;

namespace AuctionHub.Api;

[JsonConverter(typeof(JsonStringEnumConverter<AuditAction>))]
public enum AuditAction
{
    PUBLISHED,
    OFFER_ACCEPTED,
    SETTLED,
    CANCELLED,
    USER_BLOCKED,
    USER_UNBLOCKED
}

public record AuditRecord
{
    public required Guid Id { get; init; }

    public required Guid ActorId { get; init; }

    public Guid? AuctionId { get; init; }

    public Guid? TargetUserId { get; init; }

    public required AuditAction Action { get; init; }

    public string? Reason { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }
}

public record AuditList
{
    public string? NextCursor { get; init; }

    public required DateTimeOffset ServerTime { get; init; }

    public required IReadOnlyList<AuditRecord> Items { get; init; }
}
