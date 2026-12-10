-- For local testing

INSERT INTO users
  (id,                email,                 display_name, password_hash, role,     blocked_at) VALUES
  (gen_random_uuid(), 'admin@example.com',   'Admin',      'HASH',        'ADMIN',  NULL      ),
  (gen_random_uuid(), 'seller@example.com',  'Seller',     'HASH',        'MEMBER', NULL      ),
  (gen_random_uuid(), 'bidder@example.com',  'Bidder',     'HASH',        'MEMBER', NULL      ),
  (gen_random_uuid(), 'bidder2@example.com', 'Bidder2',    'HASH',        'MEMBER', NULL      ),
  (gen_random_uuid(), 'watcher@example.com', 'Watcher',    'HASH',        'MEMBER', NULL      ),
  (gen_random_uuid(), 'blocked@example.com', 'Blocked',    'HASH',        'MEMBER', now()     );

INSERT INTO auctions
  (id,                seller_id,                                            title,               description, category,       type,         state,       start_at,                     end_at,                       revision, offer_sequence, ended_at,                  cancelled_at, cancelled_by,                                cancellation_reason) VALUES
  (gen_random_uuid(), (SELECT id FROM users WHERE display_name = 'Seller'), 'scheduled',         '',          'COLLECTIBLES', 'ASCENDING',  'SCHEDULED', now() + interval '5 minutes', now() + interval '1 day',     0,        0,              NULL,                      NULL,         NULL,                                        NULL               ),
  (gen_random_uuid(), (SELECT id FROM users WHERE display_name = 'Seller'), 'ascending active',  '',          'VEHICLES',     'ASCENDING',  'ACTIVE',    now() - interval '1 hour',    now() + interval '5 minutes', 0,        3,              NULL,                      NULL,         NULL,                                        NULL               ),
  (gen_random_uuid(), (SELECT id FROM users WHERE display_name = 'Seller'), 'same bidder',       '',          'HOME',         'ASCENDING',  'ACTIVE',    now() - interval '1 hour',    now() + interval '1 day',     0,        2,              NULL,                      NULL,         NULL,                                        NULL               ),
  (gen_random_uuid(), (SELECT id FROM users WHERE display_name = 'Seller'), 'descending active', '',          'ELECTRONICS',  'DESCENDING', 'ACTIVE',    now() - interval '1 hour',    now() + interval '5 minutes', 0,        0,              NULL,                      NULL,         NULL,                                        NULL               ),
  (gen_random_uuid(), (SELECT id FROM users WHERE display_name = 'Seller'), 'sealed active',     '',          'EQUIPMENT',    'SEALED',     'ACTIVE',    now() - interval '1 hour',    now() + interval '5 minutes', 0,        2,              NULL,                      NULL,         NULL,                                        NULL               ),
  (gen_random_uuid(), (SELECT id FROM users WHERE display_name = 'Seller'), 'cancelled',         '',          'OTHER',        'ASCENDING',  'CANCELLED', now() + interval '3 days',    now() + interval '4 days',    0,        1,              NULL,                      now(),        (SELECT id FROM users WHERE role = 'ADMIN'), 'Reason'           ),
  (gen_random_uuid(), (SELECT id FROM users WHERE display_name = 'Seller'), 'ended sold',        '',          'OTHER',        'DESCENDING', 'ENDED',     now() - interval '3 days',    now() - interval '2 days',    0,        1,              now() - interval '2 days', NULL,         NULL,                                        NULL               ),
  (gen_random_uuid(), (SELECT id FROM users WHERE display_name = 'Seller'), 'ended unsold',      '',          'OTHER',        'SEALED',     'ENDED',     now() - interval '3 days',    now() - interval '2 days',    0,        0,              now() - interval '2 days', NULL,         NULL,                                        NULL               );

INSERT INTO watches
  (user_id,                                               auction_id,                                                  created_at) VALUES
  ((SELECT id FROM users WHERE display_name = 'Watcher'), (SELECT id FROM auctions WHERE title = 'scheduled'),         now()     ),
  ((SELECT id FROM users WHERE display_name = 'Blocked'), (SELECT id FROM auctions WHERE title = 'scheduled'),         now()     ),
  ((SELECT id FROM users WHERE display_name = 'Watcher'), (SELECT id FROM auctions WHERE title = 'ascending active'),  now()     ),
  ((SELECT id FROM users WHERE display_name = 'Bidder'),  (SELECT id FROM auctions WHERE title = 'ascending active'),  now()     ),
  ((SELECT id FROM users WHERE display_name = 'Watcher'), (SELECT id FROM auctions WHERE title = 'descending active'), now()     ),
  ((SELECT id FROM users WHERE display_name = 'Bidder2'), (SELECT id FROM auctions WHERE title = 'descending active'), now()     ),
  ((SELECT id FROM users WHERE display_name = 'Watcher'), (SELECT id FROM auctions WHERE title = 'cancelled'),         now()     ),
  ((SELECT id FROM users WHERE display_name = 'Watcher'), (SELECT id FROM auctions WHERE title = 'ended sold'),        now()     ),
  ((SELECT id FROM users WHERE display_name = 'Bidder2'), (SELECT id FROM auctions WHERE title = 'ended unsold'),      now()     );

INSERT INTO offers
  (id,                auction_id,                                                 bidder_id,                                             kind,       amount_cents, sequence, accepted_at                  ) VALUES
  (gen_random_uuid(), (SELECT id FROM auctions WHERE title = 'ascending active'), (SELECT id FROM users WHERE display_name = 'Bidder'),  'BID',      10000,        1,        now() - interval '30 minutes'),
  (gen_random_uuid(), (SELECT id FROM auctions WHERE title = 'ascending active'), (SELECT id FROM users WHERE display_name = 'Bidder2'), 'BID',      10500,        2,        now() - interval '20 minutes'),
  (gen_random_uuid(), (SELECT id FROM auctions WHERE title = 'ascending active'), (SELECT id FROM users WHERE display_name = 'Bidder'),  'BID',      11000,        3,        now() - interval '10 minutes'),

  (gen_random_uuid(), (SELECT id FROM auctions WHERE title = 'same bidder'),      (SELECT id FROM users WHERE display_name = 'Bidder'),  'BID',      10000,        1,        now() - interval '20 minutes'),
  (gen_random_uuid(), (SELECT id FROM auctions WHERE title = 'same bidder'),      (SELECT id FROM users WHERE display_name = 'Bidder'),  'BID',      10500,        2,        now() - interval '10 minutes'),

  (gen_random_uuid(), (SELECT id FROM auctions WHERE title = 'sealed active'),    (SELECT id FROM users WHERE display_name = 'Bidder'),  'SEALED',   15000,        1,        now() - interval '20 minutes'),
  (gen_random_uuid(), (SELECT id FROM auctions WHERE title = 'sealed active'),    (SELECT id FROM users WHERE display_name = 'Bidder2'), 'SEALED',   20000,        2,        now() - interval '10 minutes'),

  (gen_random_uuid(), (SELECT id FROM auctions WHERE title = 'cancelled'),        (SELECT id FROM users WHERE display_name = 'Bidder'),  'BID',      10000,        1,        now() - interval '1 day'     ),

  (gen_random_uuid(), (SELECT id FROM auctions WHERE title = 'ended sold'),       (SELECT id FROM users WHERE display_name = 'Bidder'),  'PURCHASE', 12000,        1,        now() - interval '2 days'    );

UPDATE auctions
SET highest_offer_id = (
    SELECT o.id
    FROM offers o
    WHERE o.auction_id = auctions.id AND
          o.sequence = auctions.offer_sequence
)
WHERE offer_sequence > 0 AND type NOT IN ('SEALED');

INSERT INTO auction_results
  (auction_id,                                             outcome,  winning_offer_id,                                                   winner_id,                                            winning_amount_cents, settled_at               ) VALUES
  ((SELECT id FROM auctions WHERE title = 'ended sold'),   'SOLD',   (SELECT highest_offer_id FROM auctions WHERE title = 'ended sold'), (SELECT id FROM users WHERE display_name = 'Bidder'), 12000,                now() - interval '2 days'),
  ((SELECT id FROM auctions WHERE title = 'ended unsold'), 'UNSOLD', NULL,                                                               NULL,                                                 NULL,                 now() - interval '2 days');

INSERT INTO outbox_events
  (id,                auction_id,                                                  kind,                payload, occurred_at, processed_at, attempts, next_attempt_at, lease_until, recipient_cursor) VALUES
  (gen_random_uuid(), (SELECT id FROM auctions WHERE title = 'scheduled'),         'STARTING_SOON',     '{}',    now(),       NULL,         0,        now(),           NULL,        NULL            ),
  (gen_random_uuid(), (SELECT id FROM auctions WHERE title = 'ascending active'),  'AUCTION_STARTED',   '{}',    now(),       NULL,         0,        now(),           NULL,        NULL            ),
  (gen_random_uuid(), (SELECT id FROM auctions WHERE title = 'ascending active'),  'ENDING_SOON',       '{}',    now(),       NULL,         0,        now(),           NULL,        NULL            ),
  (gen_random_uuid(), (SELECT id FROM auctions WHERE title = 'ascending active'),  'BID_ACCEPTED',      '{}',    now(),       NULL,         0,        now(),           NULL,        NULL            ),
  (gen_random_uuid(), (SELECT id FROM auctions WHERE title = 'same bidder'),       'BID_ACCEPTED',      '{}',    now(),       NULL,         0,        now(),           NULL,        NULL            ),
  (gen_random_uuid(), (SELECT id FROM auctions WHERE title = 'descending active'), 'ENDING_SOON',       '{}',    now(),       NULL,         0,        now(),           NULL,        NULL            ),
  (gen_random_uuid(), (SELECT id FROM auctions WHERE title = 'sealed active'),     'ENDING_SOON',       '{}',    now(),       NULL,         0,        now(),           NULL,        NULL            ),
  (gen_random_uuid(), (SELECT id FROM auctions WHERE title = 'cancelled'),         'AUCTION_CANCELLED', '{}',    now(),       NULL,         0,        now(),           NULL,        NULL            ),
  (gen_random_uuid(), (SELECT id FROM auctions WHERE title = 'ended sold'),        'AUCTION_ENDED',     '{}',    now(),       NULL,         0,        now(),           NULL,        NULL            ),
  (gen_random_uuid(), (SELECT id FROM auctions WHERE title = 'ended unsold'),      'AUCTION_ENDED',     '{}',    now(),       NULL,         0,        now(),           NULL,        NULL            );

INSERT INTO push_subscriptions
  (id,                user_id,                                               endpoint, p256dh, auth, device_label,   created_at) VALUES
  (gen_random_uuid(), (SELECT id FROM users WHERE display_name = 'Watcher'), '',       '',     '',   'Smart fridge', now()     );
