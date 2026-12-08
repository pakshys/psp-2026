using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Route("Auctions")]
public class AuctionsController (IIdentityService identity) : ControllerBase
{
    [Authorize, HttpPost("{id:guid}/images")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public Task<IActionResult> UploadImages(Guid id, [FromForm] IFormFile file, CancellationToken ct)
    {
        throw new NotImplementedException();
    }

    [Authorize, HttpDelete("{id:guid}/images/{imageId:guid}")]
    public Task<IActionResult> DeleteDraftImages(Guid id, Guid imageId, CancellationToken ct)
    {
        throw new NotImplementedException();
    }
}