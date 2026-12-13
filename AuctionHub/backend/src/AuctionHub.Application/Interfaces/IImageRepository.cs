namespace AuctionHub.Application.Interfaces;

public interface IImageRepository
{
    Task<IReadOnlyList<int>> GetPositionsAsync(Guid auctionId, CancellationToken ct);
    Task UploadAsync(AuctionImage image, CancellationToken ct);
}
