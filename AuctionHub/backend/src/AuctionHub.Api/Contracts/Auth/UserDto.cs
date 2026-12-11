using AuctionHub.Domain.Accounts;

namespace AuctionHub.Api.Contracts.Auth;

public record UserDto
{
    public required Guid Id { get; init; }
    public required string Email { get; init; }
    public required string DisplayName { get; init; }
    public required Role Role { get; init; }

    public static UserDto From(User u) => new()
    {
        Id = u.Id,
        Email = u.Email,
        DisplayName = u.DisplayName,
        Role = u.Role
    };
}