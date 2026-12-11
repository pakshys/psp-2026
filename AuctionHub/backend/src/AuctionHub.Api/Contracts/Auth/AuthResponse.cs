using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AuctionHub.Api;

[JsonConverter(typeof(JsonStringEnumConverter<UserRole>))]
public enum UserRole
{
    MEMBER,
    ADMIN
}

public record UserDto
{
    public required Guid Id { get; init; }

    public required string Email { get; init; }

    public required string DisplayName { get; init; }

    public required UserRole Role { get; init; }
}

public record AuthResponse
{
    public required UserDto User { get; init; }

    public required string CsrfToken { get; init; }

    public required DateTimeOffset ServerTime { get; init; }
}