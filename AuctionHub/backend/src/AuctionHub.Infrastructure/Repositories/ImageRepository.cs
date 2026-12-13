using AuctionHub.Application.Interfaces;
using AuctionHub.Infrastructure.Persistence;
using Dapper;

namespace AuctionHub.Infrastructure.Repositories;

public class ImageRepository(UnitOfWork uow) : IImageRepository
{
    public async Task<IReadOnlyList<int>> GetPositionsAsync(Guid auctionId, CancellationToken ct) =>
        (
            await uow.Connection.QueryAsync<int>(
                new CommandDefinition(
                    """
                    SELECT position
                    FROM auction_images
                    WHERE auction_id = @auctionId
                    """,
                    new { auctionId },
                    uow.Transaction,
                    cancellationToken: ct
                )
            )
        ).ToList();

    public async Task UploadAsync(AuctionImage image, CancellationToken ct) =>
        await uow.Connection.ExecuteAsync(
            new CommandDefinition(
                """
                INSERT INTO auction_images
                    (id,  auction_id, storage_key, position,  media_type,    size_bytes, created_at) VALUES
                    (@Id, @AuctionId, @StorageKey, @Position, @media::media, @SizeBytes, @CreatedAt)
                """,
                new
                {
                    image.Id,
                    image.AuctionId,
                    image.StorageKey,
                    image.Position,
                    media = image.MediaType.ToString(),
                    image.SizeBytes,
                    image.CreatedAt,
                },
                transaction: uow.Transaction,
                cancellationToken: ct
            )
        );
}
