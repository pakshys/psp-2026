using AuctionHub.Application.Common;
using AuctionHub.Application.Errors;
using AuctionHub.Application.Interfaces;
using AuctionHub.Application.Models;
using AuctionHub.Domain.Accounts;
using AuctionHub.Domain.Moderation;

namespace AuctionHub.Application.Services;

public class ModerationService(
    IUnitOfWork uow,
    IUserRepository users,
    ISessionRepository sessions,
    IPushSubscriptionRepository push,
    IAuditRepository audits)
{
    private const int ReasonMinLength = 10;
    private const int ReasonMaxLength = 500;
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;

    public async Task<UserSummary> BlockUserAsync(Guid adminId, Guid targetId, string? reason, CancellationToken ct = default)
    {
        var cleanReason = ValidateReason(reason);

        await uow.BeginAsync(ct);
        var now = await uow.GetDbTimeAsync(ct);

        var target = await users.GetByIdForUpdateAsync(targetId, ct);
        if (target is null)
            throw new NotFoundException();

        if (target.Id == adminId)
            throw new ForbiddenException("You cannot block yourself");
        if (target.Role == Role.ADMIN)
            throw new ForbiddenException("You cannot block an admin");

        if (target.BlockedAt is not null)
            return ToSummary(target, target.BlockedAt);

        await users.BlockAsync(targetId, now, ct);
        await sessions.RevokeAllAsync(targetId, now, ct);
        await push.DeleteAllByUserAsync(targetId, ct);

        await audits.InsertAsync(new AuditAction{
            Id = Guid.NewGuid(),
            ActorId = adminId,
            AuctionId = null,
            TargetUserId = targetId,
            Action = AuditActionType.USER_BLOCKED,
            Reason = cleanReason,
            CreatedAt = now}, ct);

        await uow.CommitAsync(ct);
        return ToSummary(target, now);
    }

    public async Task<UserSummary> UnblockUserAsync(Guid adminId, Guid targetId, CancellationToken ct = default)
    {
        await uow.BeginAsync(ct);
        var now = await uow.GetDbTimeAsync(ct);

        var target = await users.GetByIdForUpdateAsync(targetId, ct);
        if (target is null)
            throw new NotFoundException();

        if (target.BlockedAt is null)
            return ToSummary(target, null);

        await users.UnblockAsync(targetId, ct);
        await audits.InsertAsync(new AuditAction{
            Id = Guid.NewGuid(),
            ActorId = adminId,
            AuctionId = null,
            TargetUserId = targetId,
            Action = AuditActionType.USER_UNBLOCKED,
            Reason = null,
            CreatedAt = now}, ct);

        await uow.CommitAsync(ct);

        return ToSummary(target, null);
    }

    public async Task<(List<AuditAction> Items, string? NextCursor)> ListAuditAsync(
        Guid? auctionId, Guid? userId, int? limit, string? cursor, CancellationToken ct = default)
    {
        var take = Math.Clamp(limit ?? DefaultPageSize, 1, MaxPageSize);
        var filters = $"audit|{auctionId}|{userId}";

        DateTimeOffset? cursorAt = null;
        Guid? cursorId = null;
        if (cursor is not null)
        {
            var c = Cursor.Decode(cursor, filters);
            cursorAt = c.CreatedAt;
            cursorId = c.Id;
        }

        var rows = await audits.ListAsync(auctionId, userId, cursorAt, cursorId, take + 1, ct);
        var page = rows.Take(take).ToList();
        var next = rows.Count > take
            ? Cursor.Encode(page[^1].CreatedAt, page[^1].Id, filters)
            : null;

        return (page, next);
    }

    public async Task<(List<UserSummary> Items, string? NextCursor)> ListUsersAsync(
        string? q, bool? blocked, int? limit, string? cursor)
    {
        var take = Math.Clamp(limit ?? DefaultPageSize, 1, MaxPageSize);
        var filters = $"users|{q}|{blocked}";

        DateTimeOffset? cursorAt = null;
        Guid? cursorId = null;
        if (cursor is not null)
        {
            var c = Cursor.Decode(cursor, filters);
            cursorAt = c.CreatedAt;
            cursorId = c.Id;
        }

        var rows = await users.ListAsync(q, blocked, cursorAt, cursorId, take + 1);
        var page = rows.Take(take).ToList();
        var next = rows.Count > take
            ? Cursor.Encode(page[^1].CreatedAt, page[^1].Id, filters)
            : null;

        return (page, next);
    }

    private static string ValidateReason(string? reason)
    {
        var trimmed = (reason ?? "").Trim();
        if (trimmed.Length < ReasonMinLength || trimmed.Length > ReasonMaxLength)
            throw new AppValidationException(new Dictionary<string, string>
            {
                ["reason"] = $"Reason must be between {ReasonMinLength} and {ReasonMaxLength} characters"
            });
        return trimmed;
    }

    private static UserSummary ToSummary(User user, DateTimeOffset? blockedAt)
    {
        return new UserSummary
        {
            Id = user.Id, 
            Email = user.Email,
            DisplayName = user.DisplayName,
            Role = user.Role,
            BlockedAt = blockedAt,
            CreatedAt = user.CreatedAt
        };
    }
}
