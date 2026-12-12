using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AuctionHub.Api.Contracts.Auth;
using AuctionHub.Application.Services;
using AuctionHub.Application.Identity;
using AuctionHub.Api.Http;
using AuctionHub.Domain.Accounts;
using Microsoft.AspNetCore.Authentication.OAuth;
using AuctionHub.Api.Auth;

namespace AuctionHub.Api.Controllers;

[ApiController]
[Route("auth")]
public class AuthController(IdentityService identity) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
    {    
        var result = await identity.RegisterAsync(new RegisterInput(
            request.Email, request.DisplayName, request.Password, DeviceLabelBuilder.From(UserAgent())
        ));
        SessionCookie.Set(Response, result.SessionToken, Request.IsHttps);
        return StatusCode(201, ToResponse(result.User, result.CsrfToken));
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await identity.LoginAsync(new LoginInput(
            request.Email, request.Password, DeviceLabelBuilder.From(UserAgent())
        ));
        SessionCookie.Set(Response, result.SessionToken, Request.IsHttps);
        return Ok(ToResponse(result.User, result.CsrfToken));
    }

    [Authorize, HttpGet("session")]
    public async Task<IActionResult> GetSession(CancellationToken ct)
    {
        var us = (UserSession)HttpContext.Items[SessionAuthHandler.ItemsKey]!;
        var csrf = await identity.RefreshCsrfTokenAsync(User.SessionId());
        return Ok(ToResponse(us.User, csrf));
    }

    [Authorize, HttpDelete("session")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await identity.LogoutAsync(User.SessionId(), User.UserId());
        SessionCookie.Delete(Response);
        return NoContent();
    }

    private string? UserAgent() => Request.Headers.UserAgent.ToString();

    private static AuthResponse ToResponse(User user, string csrf) => new()
    {
        User = UserDto.From(user),
        CsrfToken = csrf,
        ServerTime = DateTimeOffset.UtcNow
    };
}