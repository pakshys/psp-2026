namespace AuctionHub.Application.Interfaces;

public record ProcessedImage(byte[] Content, Media MediaType);

public interface IImageProcessor
{
    ProcessedImage Process(byte[] data);
}
