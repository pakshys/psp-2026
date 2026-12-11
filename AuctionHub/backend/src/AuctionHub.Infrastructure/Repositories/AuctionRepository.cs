using AuctionHub.Application.Interfaces;
using AuctionHub.Infrastructure.Persistence;
using Dapper;

namespace AuctionHub.Infrastructure.Repositories;


public class AuctionRepository(UnitOfWork uow) : IAuctionRepository
{
    public async Task InsertAsync(Auction auction)
    {
        await uow.Connection.ExecuteAsync(
            """
            INSERT INTO auctions
            (id, seller_id, type, state, revision, offer_sequence, created_at, updated_at, title, description, category, start_at, end_at)
            VALUES
            (@Id, @SellerId, @Type::type, @State::state, @Revision, @OfferSequence, @CreatedAt, @UpdatedAt, @Title, @Description, @Category::category, @StartAt, @EndAt)
            """,
            new
            {
                auction.Id,
                auction.SellerId,
                Type = auction.Type.ToString(),
                State = auction.State.ToString(),
                auction.Revision,
                auction.OfferSequence,
                auction.CreatedAt,
                auction.UpdatedAt,
                auction.Title,
                auction.Description,
                Category = auction.Category?.ToString(),
                auction.StartAt,
                auction.EndAt
            },
            transaction: uow.Transaction
        );
        await uow.Connection.ExecuteAsync(
            """
            INSERT INTO auction_price_configs
            (auction_id, starting_price_cents, increment_cents, floor_price_cents, decrement_cents, step_seconds, minimum_offer_cents)
            VALUES
            (@AuctionId, @StartingPriceCents, @IncrementCents, @FloorPriceCents, @DecrementCents, @StepSeconds, @MinimumOfferCents)
            """,
            auction.PriceConfig,
            transaction: uow.Transaction
        );
    }
}