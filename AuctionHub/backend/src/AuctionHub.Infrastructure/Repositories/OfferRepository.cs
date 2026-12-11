using AuctionHub.Application.Interfaces;
using AuctionHub.Infrastructure.Persistence;
using Dapper;

namespace AuctionHub.Infrastructure.Repositories;

public sealed class OfferRepository(UnitOfWork uow) : IOfferRepository
{
    public async Task SaveAcceptedAsync(Offer offer, long revision, string? bidAcceptedPayload, CancellationToken ct)
    {
        var command = new CommandDefinition(
            """
            INSERT INTO offers (id, auction_id, bidder_id, kind, amount_cents, sequence, accepted_at)
            VALUES (@Id, @AuctionId, @BidderId, @Kind::offer_kind, @AmountCents, @Sequence, @AcceptedAt);

            UPDATE auctions
            SET offer_sequence = @Sequence,
                revision = @Revision,
                updated_at = @AcceptedAt,
                highest_offer_id = CASE WHEN @BidAcceptedPayload IS NULL THEN highest_offer_id ELSE @Id END
            WHERE id = @AuctionId;

            INSERT INTO audit_actions (actor_id, auction_id, action, created_at)
            VALUES (@BidderId, @AuctionId, 'OFFER_ACCEPTED', @AcceptedAt);

            INSERT INTO outbox_events
                   (auction_id, kind, payload, occurred_at, attempts, next_attempt_at)
            SELECT @AuctionId, 'BID_ACCEPTED', CAST(@BidAcceptedPayload AS jsonb), @AcceptedAt, 0, @AcceptedAt
            WHERE @BidAcceptedPayload IS NOT NULL;
            """,
            new
            {
                offer.Id,
                offer.AuctionId,
                offer.BidderId,
                Kind = offer.Kind.ToString(),
                offer.AmountCents,
                offer.Sequence,
                offer.AcceptedAt,
                Revision = revision,
                BidAcceptedPayload = bidAcceptedPayload
            },
            uow.Transaction,
            cancellationToken: ct);
        await uow.Connection.ExecuteAsync(command);
    }

    public async Task<List<Offer>> ListByAuctionAsync(Guid auctionId, CancellationToken ct)
    {
        var command = new CommandDefinition(
            """
            SELECT id, auction_id AS AuctionId, bidder_id AS BidderId, kind, amount_cents AS AmountCents,
                   sequence, accepted_at AS AcceptedAt
            FROM offers
            WHERE auction_id = @AuctionId
            """,
            new { AuctionId = auctionId }, uow.Transaction, cancellationToken: ct);
        return (await uow.Connection.QueryAsync<Offer>(command)).ToList();
    }

    public async Task<Offer?> GetLatestByBidderAsync(Guid auctionId, Guid bidderId, CancellationToken ct)
    {
        var command = new CommandDefinition(
            """
            SELECT id, auction_id AS AuctionId, bidder_id AS BidderId, kind, amount_cents AS AmountCents,
                   sequence, accepted_at AS AcceptedAt
            FROM offers
            WHERE auction_id = @AuctionId AND bidder_id = @BidderId
            ORDER BY sequence DESC
            LIMIT 1
            """,
            new { AuctionId = auctionId, BidderId = bidderId }, uow.Transaction, cancellationToken: ct);
        return await uow.Connection.QuerySingleOrDefaultAsync<Offer>(command);
    }

    public async Task<List<Offer>> ListPageAsync(Guid auctionId, long? beforeSequence, int take, CancellationToken ct)
    {
        var command = new CommandDefinition(
            """
            SELECT id, auction_id AS AuctionId, bidder_id AS BidderId, kind, amount_cents AS AmountCents,
                   sequence, accepted_at AS AcceptedAt
            FROM offers
            WHERE auction_id = @AuctionId
              AND (@BeforeSequence IS NULL OR sequence < @BeforeSequence)
            ORDER BY sequence DESC
            LIMIT @Take
            """,
            new { AuctionId = auctionId, BeforeSequence = beforeSequence, Take = take },
            uow.Transaction,
            cancellationToken: ct);
        return (await uow.Connection.QueryAsync<Offer>(command)).ToList();
    }
}
