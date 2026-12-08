public record User(
    Guid Id,
    string Email,
    string DisplayName,
    string PasswordHash,
    Role Role,
    DateTime? BlockedAt,
    DateTime CreatedAt
);
