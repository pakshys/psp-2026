using System.Security.Claims;

namespace AuctionHub.Api.Services;

public sealed class IdentityService : IIdentityService
{
    public Guid? GetCurrentUserId(ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? user.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) ? id : null;
    }
}
