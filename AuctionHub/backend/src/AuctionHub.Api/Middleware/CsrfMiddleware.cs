using System.Security.Cryptography;
using System.Text;
using AuctionHub.Application.Errors;
using AuctionHub.Application.Identity;
using AuctionHub.Application.Interfaces;
using Microsoft.AspNetCore.Authentication;

namespace AuctionHub.Api.Auth;

public class CsrfMiddleware(RequestDelegate next, ITokenGenerator tokenGenerator)
{
    private static HashSet<string> Safe = ["GET", "HEAD", "OPTIONS"];

    public async Task InvokeAsync(HttpContext context)
    {
        if (!Safe.Contains(context.Request.Method))
        {
            await context.AuthenticateAsync(SessionAuthHandler.Scheme);

            if (context.Items[SessionAuthHandler.ItemsKey] is UserSession us)
            {
                var header = context.Request.Headers["X-CSRF-Token"].ToString();
                var valid = header.Length > 0 && CryptographicOperations.FixedTimeEquals(
                    Encoding.UTF8.GetBytes(tokenGenerator.Hash(header)),
                    Encoding.UTF8.GetBytes(us.Session.CsrfTokenHash
                ));
                
                if (!valid)
                    throw new CsrfInvalidException();
            }
        }
        await next(context);
    }
}