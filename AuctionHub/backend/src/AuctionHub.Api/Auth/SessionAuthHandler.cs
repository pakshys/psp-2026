using System.Data;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using AuctionHub.Application.Services;
using System.Security.Claims;
using AuctionHub.Application.Errors;
using AuctionHub.Api.Contracts.Common;

namespace AuctionHub.Api.Auth;

public class SessionAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IdentityService identity
    ) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string Scheme = "Session";
    public const string CookieName = "auctionhub_session";
    public const string ItemsKey = "UserSession";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Cookies.TryGetValue(CookieName, out var token) || string.IsNullOrEmpty(token))
            return AuthenticateResult.NoResult();

        try
        {
            var userAndSession = await identity.AuthenticateAsync(token);
            Context.Items[ItemsKey] = userAndSession;

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userAndSession.User.Id.ToString()),
                new Claim(ClaimTypes.Role, userAndSession.User.Role.ToString()),
                new Claim("session_id", userAndSession.Session.Id.ToString())
            };
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme));
            return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme));
        }
        catch (UnauthenticatedException)
        {
            return AuthenticateResult.Fail("Invalid session");
        }
        // ignore AccountBlockedException, middleware will handle it
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties) =>
        WriteError(401, ErrorCodes.Unauthenticated, "Authentication required");

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties) =>
        WriteError(403, ErrorCodes.Forbidden, "You do not have access to this resource");

    private Task WriteError(int status, string code, string message)
    {
        Response.StatusCode = status;
        return Response.WriteAsJsonAsync(new ErrorResponse(
            new ErrorInfo(code, message, null, Context.TraceIdentifier),
            DateTimeOffset.UtcNow
        ));
    }
}
