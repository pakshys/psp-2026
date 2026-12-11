using AuctionHub.Application.Interfaces;
using AuctionHub.Application.Models;
using AuctionHub.Infrastructure.Persistence;
using Dapper;

namespace AuctionHub.Infrastructure.Repositories;

public sealed class AuctionTransitions(UnitOfWork uow) : IAuctionTransitions
{
    public async Task<AuctionSnapshot> ApplyDueAsync(AuctionSnapshot auction, DateTimeOffset now, CancellationToken ct)
    {
        if (auction.State == AuctionState.SCHEDULED && auction.StartAt.HasValue && now >= auction.StartAt.Value && auction.EndAt.HasValue && now < auction.EndAt.Value)
        {
            var command = new CommandDefinition(
                """
                UPDATE auctions
                SET state = 'ACTIVE', revision = revision + 1, updated_at = @Now
                WHERE id = @AuctionId;
                SELECT id, seller_id AS SellerId, type, state, start_at AS StartAt, end_at AS EndAt,
                       revision, offer_sequence AS OfferSequence
                FROM auctions WHERE id = @AuctionId
                """,
                new { AuctionId = auction.Id, Now = now }, uow.Transaction, cancellationToken: ct);
            return await uow.Connection.QuerySingleAsync<AuctionSnapshot>(command);
        }

        if ((auction.State == AuctionState.SCHEDULED || auction.State == AuctionState.ACTIVE) && auction.EndAt.HasValue && now >= auction.EndAt.Value)
        {
            var command = new CommandDefinition(
                """
                UPDATE auctions
                SET state = 'ENDED', revision = revision + 1, updated_at = @Now,
                    ended_at = COALESCE(ended_at, @Now)
                WHERE id = @AuctionId;
                SELECT id, seller_id AS SellerId, type, state, start_at AS StartAt, end_at AS EndAt,
                       revision, offer_sequence AS OfferSequence
                FROM auctions WHERE id = @AuctionId
                """,
                new { AuctionId = auction.Id, Now = now }, uow.Transaction, cancellationToken: ct);
            return await uow.Connection.QuerySingleAsync<AuctionSnapshot>(command);
        }

        return auction;
    }
}
