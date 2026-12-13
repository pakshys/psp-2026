using AuctionHub.Domain.Moderation;

namespace AuctionHub.Application.Interfaces;

public interface IAuditRepository
{
    Task InsertAsync(AuditAction action, CancellationToken ct);

    Task<List<AuditAction>> ListAsync(
        Guid? auctionId,
        Guid? userId,
        DateTimeOffset? cursorCreatedAt,
        Guid? cursorId,
        int limit,
        CancellationToken ct
    );
}