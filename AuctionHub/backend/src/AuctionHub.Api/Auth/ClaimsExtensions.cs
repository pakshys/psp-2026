using System.Security.Claims;

namespace AuctionHub.Api.Auth;

public static class ClaimsExtensions
{
    public static Guid UserId(this ClaimsPrincipal p) =>
        Guid.Parse(p.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static Guid SessionId(this ClaimsPrincipal p) =>
        Guid.Parse(p.FindFirstValue("session_id")!);
}