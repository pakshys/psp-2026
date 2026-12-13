namespace AuctionHub.Domain.Moderation;

public enum AuditActionType
{
    PUBLISHED,
    OFFER_ACCEPTED,
    SETTLED,
    CANCELLED,
    USER_BLOCKED,
    USER_UNBLOCKED
}