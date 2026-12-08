public record PushDelivery(
    Guid Id,
    Guid NotificationId,
    Guid SubscriptionId,
    PushDeliveryState State,
    int Attempts,
    DateTime NextAttemptAt,
    DateTime ExpiresAt,
    string? LastErrorCode
);
