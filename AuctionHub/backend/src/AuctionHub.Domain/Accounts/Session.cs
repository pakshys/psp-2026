public record Session(
    Guid Id,
    Guid UserId,
    string TokenHash,
    string CsrfTokenHash,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    DateTime? RevokedAt,
    string DeviceLabel
);
