using AuctionHub.Api.Auth;
using AuctionHub.Application.Errors;
using AuctionHub.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Route("auctions")]
public class ImagesController(ImageService imageService) : ControllerBase
{
    [Authorize, HttpPost("{id:guid}/images")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<IActionResult> UploadImages(
        Guid id,
        [FromForm] IFormFile file,
        CancellationToken ct
    )
    {
        if (file.Length > 5 * 1024 * 1024)
            throw new PayloadTooLargeException();

        using var buffer = new MemoryStream((int)file.Length);
        await using (var stream = file.OpenReadStream())
            await stream.CopyToAsync(buffer, ct);

        var image = await imageService.UploadAsync(id, User.UserId(), buffer.ToArray(), ct);

        return StatusCode(
            201,
            new
            {
                id = image.Id,
                url = "", // frontend expects to receive an url to the GET endpoint here, but the spec doesn't define a GET endpoint for images ¯\_(ツ)_/¯
                position = image.Position,
                serverTime = image.CreatedAt,
            }
        );
    }

    [Authorize, HttpDelete("{id:guid}/images/{imageId:guid}")]
    public async Task<IActionResult> DeleteDraftImages(Guid id, Guid imageId, CancellationToken ct)
    {
        await imageService.DeleteAsync(id, imageId, User.UserId(), ct);
        return StatusCode(204);
    }
}
