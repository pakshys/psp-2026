ALTER TABLE auction_images
    DROP CONSTRAINT auction_images_auction_id_fkey,
    ADD CONSTRAINT auction_images_auction_id_fkey
        FOREIGN KEY (auction_id) REFERENCES auctions (id) ON DELETE CASCADE;

ALTER TABLE auction_price_configs
    DROP CONSTRAINT auction_price_configs_auction_id_fkey,
    ADD CONSTRAINT auction_price_configs_auction_id_fkey
        FOREIGN KEY (auction_id) REFERENCES auctions (id) ON DELETE CASCADE;