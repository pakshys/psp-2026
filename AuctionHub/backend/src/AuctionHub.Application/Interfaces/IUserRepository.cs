using AuctionHub.Domain.Accounts;

namespace AuctionHub.Application.Interfaces;

public interface IUserRepository
{
    Task InsertAsync(User user);
    Task<User?> GetByIdAsync(Guid id);
    Task<User?> GetByEmailAsync(string email);
    Task<bool> BlockAsync(Guid id, DateTimeOffset now);
    Task<bool> UnblockAsync(Guid id);
    Task<IEnumerable<User>> GetAllAsync();
    Task<bool> LockForParticipationAsync(Guid userId, CancellationToken ct);
}