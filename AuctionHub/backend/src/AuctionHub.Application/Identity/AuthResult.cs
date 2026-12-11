using AuctionHub.Domain.Accounts;

namespace AuctionHub.Application.Identity;

public record AuthResult(
    User User,
    string SessionToken,
    string CsrfToken
);