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

    public Task<string?> DeleteAsync(Guid auctionId, Guid imageId, CancellationToken ct) =>
        uow.Connection.QuerySingleOrDefaultAsync<string>(
            new CommandDefinition(
                """
                DELETE FROM auction_images
                WHERE id = @imageId AND
                      auction_id = @auctionId
                RETURNING storage_key
                """,
                new { auctionId, imageId },
                uow.Transaction,
                cancellationToken: ct
            )
        );

    public async Task<IReadOnlyList<string>> GetKeysAsync(Guid auctionId, CancellationToken ct) =>
        (
            await uow.Connection.QueryAsync<string>(
                new CommandDefinition(
                    """
                    SELECT storage_key
                    FROM auction_images
                    WHERE auction_id = @auctionId
                    """,
                    new { auctionId },
                    uow.Transaction,
                    cancellationToken: ct
                )
            )
        ).ToList();

    public Task<AuctionImage?> GetAsync(Guid auctionId, Guid imageId, CancellationToken ct) =>
        uow.Connection.QuerySingleOrDefaultAsync<AuctionImage>(
            new CommandDefinition(
                """
                SELECT *
                FROM auction_images
                WHERE id = @imageId AND
                      auction_id = @auctionId
                """,
                new { auctionId, imageId },
                uow.Transaction,
                cancellationToken: ct
            )
        );

    public async Task<IReadOnlyList<AuctionImage>> ListAsync(
        Guid auctionId,
        CancellationToken ct
    ) =>
        (
            await uow.Connection.QueryAsync<AuctionImage>(
                new CommandDefinition(
                    """
                    SELECT *
                    FROM auction_images
                    WHERE auction_id = @auctionId
                    ORDER BY position
                    """,
                    new { auctionId },
                    uow.Transaction,
                    cancellationToken: ct
                )
            )
        ).ToList();
}
