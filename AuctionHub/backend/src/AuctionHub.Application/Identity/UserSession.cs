using AuctionHub.Domain.Accounts;

namespace AuctionHub.Application.Identity;

public record UserSession(
    User User,
    Session Session
);