namespace AuctionHub.Application.Interfaces;

public interface IImageRepository
{
    Task<IReadOnlyList<int>> GetPositionsAsync(Guid auctionId, CancellationToken ct);
    Task UploadAsync(AuctionImage image, CancellationToken ct);
    Task<string?> DeleteAsync(Guid auctionId, Guid imageId, CancellationToken ct);
    Task<IReadOnlyList<string>> GetKeysAsync(Guid auctionId, CancellationToken ct);
    Task<AuctionImage?> GetAsync(Guid auctionId, Guid imageId, CancellationToken ct);
    Task<IReadOnlyList<AuctionImage>> ListAsync(Guid auctionId, CancellationToken ct);
}
