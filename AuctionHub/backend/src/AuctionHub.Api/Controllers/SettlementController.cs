
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Route("auctions/{id:guid}")]
public class SettlementController(IIdentityService identity) : ControllerBase
{
    [Authorize]
    [HttpPost("purchase")]
    public Task<ActionResult<PurchaseResponse>> PurchaseAuction(Guid id, PurchaseRequest request, CancellationToken ct)
    {
        throw new NotImplementedException();
    }

    [AllowAnonymous]
    [HttpGet("result")]
    public Task<ActionResult<ResultResponse>> GetAuctionResult(Guid id, CancellationToken ct)
    {
        throw new NotImplementedException();
    }
    
    [Authorize]
    [HttpGet("contact")]
    public Task<ActionResult<ContactResponse>> GetTransactionContact(Guid id, CancellationToken ct)
    {
        throw new NotImplementedException();
    }
}
