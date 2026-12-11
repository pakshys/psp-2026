
public sealed record OfferCommandResult(
    int Status,
    string? ErrorCode, 
    string? ErrorMessage, 
    IReadOnlyDictionary<string, long>? ErrorDetails,
    Offer? Offer, 
    long Revision, 
    DateTimeOffset ServerTime)
{

    public static OfferCommandResult Accepted(Offer offer, long revision, DateTimeOffset serverTime)
    {
        new(201, null, null, null, offer, revision, serverTime);
    }
        

    public static OfferCommandResult Rejected(
        int status, 
        string code, 
        string message, 
        DateTimeOffset serverTime,
        IReadOnlyDictionary<string, long>? details = null)
        {
        new(status, code, message, details, null, 0, serverTime);
        }
}