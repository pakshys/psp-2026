CREATE UNIQUE INDEX ux_offers_sealed_one_per_bidder
ON offers (auction_id, bidder_id)
WHERE kind = 'SEALED';
