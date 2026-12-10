namespace AuctionHub.Application.Interfaces;

public interface ITokenGenerator
{
    string Generate();
    string Hash(string raw);
}