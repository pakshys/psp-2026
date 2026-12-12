using AuctionHub.Api.Auth;
using AuctionHub.Domain.Accounts;

namespace AuctionHub.Api.Http;

public static class SessionCookie
{
    public static void Set(HttpResponse response, string token, bool secure) =>
        response.Cookies.Append(SessionAuthHandler.CookieName, token, new CookieOptions
        {
            HttpOnly = true,
            Secure = secure,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            MaxAge = TimeSpan.FromDays(7)
        });

    public static void Delete(HttpResponse response) =>
        response.Cookies.Delete(SessionAuthHandler.CookieName, new CookieOptions { Path = "/" });
}