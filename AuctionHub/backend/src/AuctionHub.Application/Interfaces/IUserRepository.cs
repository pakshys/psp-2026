using AuctionHub.Application.Models;
using AuctionHub.Domain.Accounts;

namespace AuctionHub.Application.Interfaces;

public interface IUserRepository
{
    Task InsertAsync(User user);
    Task<User?> GetByIdAsync(Guid id);
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByIdForUpdateAsync(Guid id, CancellationToken ct);
    Task<bool> BlockAsync(Guid id, DateTimeOffset now, CancellationToken ct);
    Task<bool> UnblockAsync(Guid id, CancellationToken ct);
    Task<List<UserSummary>> ListAsync(string? q, bool? blocked, DateTimeOffset? cursorCreatedAt, Guid? cursorId, int limit);
    Task<bool> LockForParticipationAsync(Guid userId, CancellationToken ct);
}