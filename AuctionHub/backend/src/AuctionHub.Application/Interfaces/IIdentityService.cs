using System.Security.Claims;

namespace AuctionHub.Api;

public interface IIdentityService
{
    Guid? GetCurrentUserId(ClaimsPrincipal user);
}
