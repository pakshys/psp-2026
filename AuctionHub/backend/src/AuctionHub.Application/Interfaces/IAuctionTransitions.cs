public interface IAuctionTransitions
{
    Task<AuctionSnapshot> ApplyDueAsync(AuctionSnapshot auction, DateTimeOffset now, CancellationToken ct);
}