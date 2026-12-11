using AuctionHub.Application.Interfaces;
using AuctionHub.Application.Models;
using AuctionHub.Infrastructure.Persistence;
using Dapper;

namespace AuctionHub.Infrastructure.Repositories;

public sealed class AuctionRepository(UnitOfWork uow) : IAuctionRepository
{
    private const string SnapshotColumns = "id, seller_id AS SellerId, type, state, start_at AS StartAt, end_at AS EndAt, revision, offer_sequence AS OfferSequence";

    public async Task<AuctionSnapshot?> GetAsync(Guid auctionId, CancellationToken ct)
    {
        var command = new CommandDefinition(
            $"SELECT {SnapshotColumns} FROM auctions WHERE id = @AuctionId",
            new { AuctionId = auctionId }, uow.Transaction, cancellationToken: ct);
        return await uow.Connection.QuerySingleOrDefaultAsync<AuctionSnapshot>(command);
    }

    public async Task<AuctionSnapshot?> GetForUpdateAsync(Guid auctionId, CancellationToken ct)
    {
        var command = new CommandDefinition(
            $"SELECT {SnapshotColumns} FROM auctions WHERE id = @AuctionId FOR UPDATE",
            new { AuctionId = auctionId }, uow.Transaction, cancellationToken: ct);
        return await uow.Connection.QuerySingleOrDefaultAsync<AuctionSnapshot>(command);
    }

    public async Task<AuctionPriceConfig?> GetPriceConfigAsync(Guid auctionId, CancellationToken ct)
    {
        var command = new CommandDefinition(
            """
            SELECT auction_id AS AuctionId, starting_price_cents AS StartingPriceCents,
                   increment_cents AS IncrementCents, floor_price_cents AS FloorPriceCents,
                   decrement_cents AS DecrementCents, step_seconds AS StepSeconds,
                   minimum_offer_cents AS MinimumOfferCents
            FROM auction_price_configs
            WHERE auction_id = @AuctionId
            """,
            new { AuctionId = auctionId }, uow.Transaction, cancellationToken: ct);
        return await uow.Connection.QuerySingleOrDefaultAsync<AuctionPriceConfig>(command);
    }
}
