CREATE TYPE role AS ENUM ('MEMBER', 'ADMIN');
CREATE TABLE users (
    id            uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    email         varchar(254) NOT NULL UNIQUE CHECK (email = lower(btrim(email))),
    display_name  varchar(50)  NOT NULL CHECK (char_length(display_name) >= 2 AND char_length(display_name) <= 50),
    password_hash text         NOT NULL,
    role          role         NOT NULL,
    blocked_at    timestamptz,
    created_at    timestamptz  NOT NULL DEFAULT clock_timestamp()
);

CREATE TABLE sessions (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id         uuid         NOT NULL REFERENCES users (id),
    token_hash      text         NOT NULL UNIQUE,
    csrf_token_hash text         NOT NULL,
    created_at      timestamptz  NOT NULL DEFAULT clock_timestamp(),
    expires_at      timestamptz  NOT NULL,
    revoked_at      timestamptz,
    device_label    varchar(100) NOT NULL
);

CREATE TYPE type AS ENUM ('ASCENDING', 'DESCENDING', 'SEALED');
CREATE TYPE state AS ENUM ('DRAFT', 'SCHEDULED', 'ACTIVE', 'ENDED', 'CANCELLED');
CREATE TYPE category AS ENUM ('COLLECTIBLES', 'VEHICLES', 'ELECTRONICS', 'HOME', 'EQUIPMENT', 'OTHER');
CREATE TABLE auctions (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    seller_id           uuid         NOT NULL REFERENCES users (id),
    title               varchar(120) NOT NULL,
    description         text         NOT NULL,
    category            category     NOT NULL,
    type                type         NOT NULL,
    state               state        NOT NULL,
    start_at            timestamptz,
    end_at              timestamptz,
    revision            bigint       NOT NULL,
    offer_sequence      bigint       NOT NULL,
    highest_offer_id    uuid,
    created_at          timestamptz  NOT NULL DEFAULT clock_timestamp(),
    updated_at          timestamptz  NOT NULL DEFAULT clock_timestamp(),
    ended_at            timestamptz,
    cancelled_at        timestamptz,
    cancelled_by        uuid REFERENCES users (id),
    cancellation_reason varchar(500)
);

CREATE DOMAIN cents AS bigint CHECK (value > 0 AND value <= 100000000);
CREATE TABLE auction_price_configs (
    auction_id           uuid PRIMARY KEY REFERENCES auctions (id),
    starting_price_cents cents,
    increment_cents      cents,
    floor_price_cents    cents,
    decrement_cents      cents,
    step_seconds         integer,
    minimum_offer_cents  cents
);

CREATE TYPE media AS ENUM ('JPEG', 'PNG', 'WEBP');
CREATE TABLE auction_images (
    id          uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    auction_id  uuid        NOT NULL REFERENCES auctions (id),
    storage_key text UNIQUE NOT NULL,
    position    integer     NOT NULL CHECK (position >= 0 AND position <= 4),
    media_type  media       NOT NULL,
    size_bytes  integer     NOT NULL,
    created_at  timestamptz NOT NULL,
    UNIQUE (auction_id, position)
);

CREATE TABLE watches (
    user_id    uuid        NOT NULL REFERENCES users (id),
    auction_id uuid        NOT NULL REFERENCES auctions (id),
    created_at timestamptz NOT NULL DEFAULT clock_timestamp(),
    PRIMARY KEY (user_id, auction_id)
);

CREATE TYPE offer_kind AS ENUM ('BID', 'SEALED', 'PURCHASE');
CREATE TABLE offers (
    id           uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    auction_id   uuid        NOT NULL REFERENCES auctions (id),
    bidder_id    uuid        NOT NULL REFERENCES users (id),
    kind         offer_kind  NOT NULL,
    amount_cents cents       NOT NULL,
    sequence     bigint      NOT NULL,
    accepted_at  timestamptz NOT NULL,
    UNIQUE (auction_id, sequence)
);

ALTER TABLE auctions
    ADD CONSTRAINT fk_auctions_highest_offer
    FOREIGN KEY (highest_offer_id) REFERENCES offers (id);

CREATE TYPE outcome AS ENUM ('SOLD', 'UNSOLD');
CREATE TABLE auction_results (
    auction_id           uuid PRIMARY KEY REFERENCES auctions (id),
    outcome              outcome NOT NULL,
    winning_offer_id     uuid REFERENCES offers (id),
    winner_id            uuid REFERENCES users  (id),
    winning_amount_cents cents,
    settled_at           timestamptz DEFAULT clock_timestamp()
);

CREATE TYPE event_kind AS ENUM ('AUCTION_STARTED', 'AUCTION_ENDED', 'AUCTION_CANCELLED', 'STARTING_SOON', 'ENDING_SOON', 'BID_ACCEPTED');
CREATE TABLE outbox_events (
    id               uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    auction_id       uuid        NOT NULL REFERENCES auctions (id),
    kind             event_kind  NOT NULL,
    payload          jsonb       NOT NULL,
    occurred_at      timestamptz NOT NULL,
    processed_at     timestamptz,
    attempts         integer     NOT NULL,
    next_attempt_at  timestamptz NOT NULL,
    lease_until      timestamptz,
    recipient_cursor text
);

CREATE TYPE notification_type AS ENUM ('OUTBID', 'STARTING_SOON', 'ENDING_SOON', 'WON', 'ENDED', 'SELLER_RESULT', 'CANCELLED');
CREATE TABLE notifications (
    id           uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    recipient_id uuid              NOT NULL REFERENCES users (id),
    event_id     uuid              NOT NULL REFERENCES outbox_events (id),
    auction_id   uuid              NOT NULL REFERENCES auctions (id),
    type         notification_type NOT NULL,
    title        varchar(160)      NOT NULL,
    body         varchar(500)      NOT NULL,
    created_at   timestamptz       NOT NULL DEFAULT clock_timestamp(),
    read_at      timestamptz,
    UNIQUE (recipient_id, event_id, type)
);

CREATE TABLE push_subscriptions (
    id           uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id      uuid         NOT NULL REFERENCES users (id),
    endpoint     text         NOT NULL UNIQUE,
    p256dh       text         NOT NULL,
    auth         text         NOT NULL,
    device_label varchar(100) NOT NULL,
    created_at   timestamptz  NOT NULL,
    disabled_at  timestamptz
);

CREATE TYPE push_delivery_state AS ENUM ('PENDING', 'SENT', 'FAILED');
CREATE TABLE push_deliveries (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    notification_id uuid                NOT NULL REFERENCES notifications (id),
    subscription_id uuid                NOT NULL REFERENCES push_subscriptions (id),
    state           push_delivery_state NOT NULL,
    attempts        integer             NOT NULL,
    next_attempt_at timestamptz         NOT NULL,
    expires_at      timestamptz         NOT NULL,
    last_error_code varchar(100),
    UNIQUE (notification_id, subscription_id)
);

CREATE TABLE idempotency_records (
    user_id         uuid        NOT NULL REFERENCES users (id),
    key             uuid        NOT NULL,
    method          varchar(10) NOT NULL,
    path            text        NOT NULL,
    request_hash    text        NOT NULL,
    response_status integer     NOT NULL,
    response_body   jsonb       NOT NULL,
    created_at      timestamptz NOT NULL,
    expires_at      timestamptz NOT NULL,
    PRIMARY KEY (user_id, key)
);

CREATE TYPE audit_action AS ENUM ('PUBLISHED', 'OFFER_ACCEPTED', 'SETTLED', 'CANCELLED', 'USER_BLOCKED', 'USER_UNBLOCKED');
CREATE TABLE audit_actions (
    id             uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    actor_id       uuid REFERENCES users (id),
    auction_id     uuid REFERENCES auctions (id),
    target_user_id uuid REFERENCES users (id),
    action         audit_action NOT NULL,
    reason         varchar(500),
    created_at     timestamptz  NOT NULL
);

CREATE TYPE reminder_kind AS ENUM ('STARTING_SOON', 'ENDING_SOON');
CREATE TABLE reminder_markers (
    auction_id uuid          NOT NULL REFERENCES auctions (id),
    kind       reminder_kind NOT NULL,
    event_id   uuid          NOT NULL UNIQUE REFERENCES outbox_events (id),
    PRIMARY KEY (auction_id, kind)
);

CREATE INDEX idx_auctions_state_start ON auctions (state, start_at);
CREATE INDEX idx_auctions_state_end ON auctions (state, end_at);
CREATE INDEX idx_auctions_seller_created_id ON auctions (seller_id, created_at, id);
CREATE INDEX idx_auctions_category_type_created_id ON auctions (category, type, created_at,id);

CREATE INDEX idx_offers_auction_amount_sequence ON offers (auction_id, amount_cents DESC, sequence ASC);
CREATE INDEX idx_offers_bidder_auction ON offers (bidder_id, auction_id);

CREATE INDEX idx_watches_auction_created ON watches (auction_id, created_at);

CREATE INDEX idx_recipient_created_id ON notifications (recipient_id, created_at DESC, id DESC);
CREATE INDEX idx_recipient_read ON notifications (recipient_id, read_at);

CREATE INDEX idx_outbox_events_processed_next ON outbox_events (processed_at,next_attempt_at);

CREATE INDEX idx_push_deliveries_state_next ON push_deliveries (state, next_attempt_at);

CREATE INDEX idx_sessions_user ON sessions (user_id);
