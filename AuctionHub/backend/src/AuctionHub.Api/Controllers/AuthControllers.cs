using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Route("auth")]
public class AuthController(IIdentityService identity) : ControllerBase
{
    [HttpPost("register")]
    public Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken ct)
        {    
            throw new NotImplementedException();
        }

    [HttpPost("login")]
    public Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct)
        {
            throw new NotImplementedException();
        }

    [Authorize, HttpGet("session")]
    public Task<ActionResult<AuthResponse>> GetSession(CancellationToken ct)
        {
            throw new NotImplementedException();
        }

    [Authorize, HttpDelete("session")]
    public Task<IActionResult> SignOutSession(CancellationToken ct)
        {
            throw new NotImplementedException();
        }
}