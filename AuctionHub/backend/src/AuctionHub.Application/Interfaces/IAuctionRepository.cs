namespace AuctionHub.Application.Interfaces;

public interface IAuctionRepository
{
    Task InsertAsync(Auction auction);
}