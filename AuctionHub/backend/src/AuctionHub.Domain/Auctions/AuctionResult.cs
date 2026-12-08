// Model, Section 14

public class AuctionResult
{
    public Guid AuctionId { get; set; }
    public AuctionOutcome Outcome { get; set; }

    public Guid? WinningOfferId { get; set; }
    public Guid? WinnerId { get; set; }

    public long? WinningAmountCents { get; set; }
    public DateTimeOffset SettledAt { get; set; }

    public static AuctionResult Sold(Guid auctionId, DateTimeOffset settledAt, Offer winningOffer)
    {
        if (winningOffer.AuctionId != auctionId)
        {
            throw new ArgumentException("Winning offer must belong to the same auction");
        }
        return new AuctionResult
        {
            AuctionId = auctionId,
            Outcome = AuctionOutcome.SOLD,
            WinningOfferId = winningOffer.Id,
            WinnerId = winningOffer.BidderId,
            WinningAmountCents = winningOffer.AmountCents,
            SettledAt = settledAt
        };
    }

    public static AuctionResult Unsold(Guid auctionId, DateTimeOffset settledAt)
    {
        return new AuctionResult
        {
            AuctionId = auctionId,
            Outcome = AuctionOutcome.UNSOLD,
            SettledAt = settledAt
        };
    }
}