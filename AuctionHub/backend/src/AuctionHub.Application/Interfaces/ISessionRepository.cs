using AuctionHub.Domain.Accounts;

namespace AuctionHub.Application.Interfaces;

public interface ISessionRepository
{
    Task InsertAsync(Session session);
    Task<Session?> GetByTokenHashAsync(string tokenHash);
    Task<List<Session>> GetAllActiveByUserIdAsync(Guid userId, DateTimeOffset now);
    Task<bool> RevokeAsync(Guid sessionId, Guid userId, DateTimeOffset now);
    Task<int> RevokeAllAsync(Guid userId, DateTimeOffset now, CancellationToken ct);
    Task<bool> UpdateCsrfTokenHashAsync(Guid sessionId, string newHash);
    Task<Session?> GetByIdAsync(Guid sessionId);
}