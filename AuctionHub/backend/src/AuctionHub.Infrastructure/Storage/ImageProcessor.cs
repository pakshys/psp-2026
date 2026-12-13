using AuctionHub.Application.Errors;
using AuctionHub.Application.Interfaces;
using ImageMagick;

namespace AuctionHub.Infrastructure.Storage;

public sealed class ImageProcessor : IImageProcessor
{
    public ProcessedImage Process(byte[] data)
    {
        try
        {
            var info = new MagickImageInfo(data);

            var (format, media) = info.Format switch
            {
                MagickFormat.Jpeg or MagickFormat.Jpg => (MagickFormat.Jpeg, Media.JPEG),
                MagickFormat.Png => (MagickFormat.Png, Media.PNG),
                MagickFormat.WebP => (MagickFormat.WebP, Media.WEBP),
                _ => throw new UnsupportedMediaTypeException(),
            };

            if (info.Width > 4096 || info.Height > 4096)
                throw new AppValidationException(
                    new() { ["file"] = "Image must be at most 4096 px per side." }
                );

            using var image = new MagickImage(data, new MagickReadSettings { Format = format });

            image.Format = format;
            image.AutoOrient();
            image.Strip();

            using var output = new MemoryStream();
            image.Write(output);

            return new ProcessedImage(output.ToArray(), media);
        }
        catch (MagickException)
        {
            throw new UnsupportedMediaTypeException();
        }
    }
}
