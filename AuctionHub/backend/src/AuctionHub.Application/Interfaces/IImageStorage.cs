namespace AuctionHub.Application.Interfaces;

public interface IImageStorage
{
    Task UploadAsync(string key, Stream content, CancellationToken ct);
    Task DeleteAsync(string key, CancellationToken ct);
    Stream Open(string key);
}
