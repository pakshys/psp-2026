using AuctionHub.Application.Errors;
using AuctionHub.Application.Interfaces;

namespace AuctionHub.Application.Services;

public class ImageService(
    IUnitOfWork uow,
    IUserRepository users,
    IAuctionRepository auctions,
    IImageRepository images,
    IImageStorage storage,
    IImageProcessor processor
)
{
    public async Task<AuctionImage> UploadAsync(
        Guid auctionId,
        Guid userId,
        byte[] data,
        CancellationToken ct
    )
    {
        await uow.BeginAsync(ct);

        if (!await users.LockForParticipationAsync(userId, ct))
            throw new AccountBlockedException();

        var auction =
            await auctions.GetAuctionForUpdateAsync(auctionId, ct) ?? throw new NotFoundException();

        if (auction.SellerId != userId && auction.State == AuctionState.DRAFT)
            throw new NotFoundException();

        if (auction.SellerId != userId)
            throw new ForbiddenException();

        if (auction.State != AuctionState.DRAFT)
            throw new InvalidStateException();

        var used = await images.GetPositionsAsync(auctionId, ct);
        var position = Enumerable.Range(0, 5).FirstOrDefault(p => !used.Contains(p), -1);
        if (position < 0)
            throw new AppValidationException(
                new() { ["file"] = "An auction can have at most 5 images." }
            );

        var processed = processor.Process(data);
        var now = await uow.GetDbTimeAsync(ct);

        var id = Guid.NewGuid();
        var image = new AuctionImage
        {
            Id = id,
            AuctionId = auctionId,
            StorageKey = $"{id}",
            Position = position,
            MediaType = processed.MediaType,
            SizeBytes = processed.Content.Length,
            CreatedAt = now,
        };

        await storage.UploadAsync(image.StorageKey, new MemoryStream(processed.Content), ct);
        try
        {
            await images.UploadAsync(image, ct);
            await uow.CommitAsync(ct);
        }
        catch
        {
            await storage.DeleteAsync(image.StorageKey, CancellationToken.None);
            throw;
        }

        return image;
    }

    public async Task DeleteAsync(Guid auctionId, Guid imageId, Guid userId, CancellationToken ct)
    {
        await uow.BeginAsync(ct);

        if (!await users.LockForParticipationAsync(userId, ct))
            throw new AccountBlockedException();

        var auction =
            await auctions.GetAuctionForUpdateAsync(auctionId, ct) ?? throw new NotFoundException();

        if (auction.SellerId != userId && auction.State == AuctionState.DRAFT)
            throw new NotFoundException();

        if (auction.SellerId != userId)
            throw new ForbiddenException();

        if (auction.State != AuctionState.DRAFT)
            throw new InvalidStateException();

        var key = await images.DeleteAsync(auctionId, imageId, ct) ?? throw new NotFoundException();
        await uow.CommitAsync(ct);

        await storage.DeleteAsync(key, ct);
    }

    public async Task<(Stream Content, string ContentType)> OpenAsync(
        Guid auctionId,
        Guid imageId,
        Guid? viewerId,
        CancellationToken ct
    )
    {
        await uow.BeginAsync(ct);

        var auction = await auctions.GetAsync(auctionId, ct) ?? throw new NotFoundException();
        if (auction.State == AuctionState.DRAFT && auction.SellerId != viewerId)
            throw new NotFoundException();

        var image = await images.GetAsync(auctionId, imageId, ct) ?? throw new NotFoundException();
        await uow.CommitAsync(ct);

        var type = image.MediaType switch
        {
            Media.PNG => "image/png",
            Media.WEBP => "image/webp",
            _ => "image/jpeg",
        };
        return (storage.Open(image.StorageKey), type);
    }
}
