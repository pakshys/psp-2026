public record IdempotencyRecord(
    Guid UserId,
    Guid Key,
    string Method,
    string Path,
    string RequestHash,
    int ResponseStatus,
    string ResponseBody,
    DateTime CreatedAt,
    DateTime ExpiresAt
);
