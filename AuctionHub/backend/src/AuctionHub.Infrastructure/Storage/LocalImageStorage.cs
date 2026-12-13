using AuctionHub.Application.Interfaces;

namespace AuctionHub.Infrastructure.Storage;

public class LocalImageStorage : IImageStorage
{
    private readonly string _path;

    public LocalImageStorage(string path)
    {
        _path = path;
        Directory.CreateDirectory(_path);
    }

    public async Task UploadAsync(string key, Stream content, CancellationToken ct)
    {
        var path = PathFor(key);
        var tmp = path + ".tmp";

        try
        {
            await using (
                var fs = new FileStream(
                    tmp,
                    FileMode.Create,
                    FileAccess.Write,
                    FileShare.None,
                    1024 * 1024,
                    useAsync: true
                )
            )
            {
                await content.CopyToAsync(fs, ct);
            }

            File.Move(tmp, path, overwrite: false);
        }
        catch
        {
            File.Delete(tmp);
            throw;
        }
    }

    public Task DeleteAsync(string key, CancellationToken ct)
    {
        File.Delete(PathFor(key));
        return Task.CompletedTask;
    }

    private string PathFor(string key) => Path.Combine(_path, key);
}
