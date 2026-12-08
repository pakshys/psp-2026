public record PushSubscription(
    Guid Id,
    Guid UserId,
    string Endpoint,
    string P256dh,
    string Auth,
    string DeviceLabel,
    DateTime CreatedAt,
    DateTime? DisabledAt
);
