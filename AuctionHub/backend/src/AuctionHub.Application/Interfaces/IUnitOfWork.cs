namespace AuctionHub.Application.Interfaces;
public interface IUnitOfWork
{
    Task BeginAsync(CancellationToken ct = default);
    Task CommitAsync(CancellationToken ct = default);
    Task<DateTimeOffset> GetDbTimeAsync(CancellationToken ct = default);
}