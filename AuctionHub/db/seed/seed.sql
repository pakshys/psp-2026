-- For local testing

INSERT INTO users
  (id,                email,                 display_name, password_hash,    role,     blocked_at) VALUES
  (gen_random_uuid(), 'admin@example.com',   'Admin',      '$PasswordHash$', 'ADMIN',  NULL      ),
  (gen_random_uuid(), 'seller@example.com',  'Seller',     '$PasswordHash$', 'MEMBER', NULL      ),
  (gen_random_uuid(), 'bidder@example.com',  'Bidder',     '$PasswordHash$', 'MEMBER', NULL      ),
  (gen_random_uuid(), 'bidder2@example.com', 'Bidder2',    '$PasswordHash$', 'MEMBER', NULL      ),
  (gen_random_uuid(), 'watcher@example.com', 'Watcher',    '$PasswordHash$', 'MEMBER', NULL      ),
  (gen_random_uuid(), 'blocked@example.com', 'Blocked',    '$PasswordHash$', 'MEMBER', now()     ),
  (gen_random_uuid(), 'victim@example.com',  'Victim',     '$PasswordHash$', 'MEMBER', NULL      );

INSERT INTO auctions
  (id,                seller_id,                                            title,               description, category,       type,         state,       start_at,                     end_at,                        revision, offer_sequence, ended_at, cancelled_at, cancelled_by,                                cancellation_reason) VALUES
  (gen_random_uuid(), (SELECT id FROM users WHERE display_name = 'Seller'), 'scheduled',         '',          'COLLECTIBLES', 'ASCENDING',  'SCHEDULED', now() + interval '5 minutes', now() + interval '1 day',      0,        0,              NULL,     NULL,         NULL,                                        NULL               ),
  (gen_random_uuid(), (SELECT id FROM users WHERE display_name = 'Seller'), 'starting',          '',          'COLLECTIBLES', 'ASCENDING',  'SCHEDULED', now(),                        now() + interval '1 day',      0,        0,              NULL,     NULL,         NULL,                                        NULL               ),
  (gen_random_uuid(), (SELECT id FROM users WHERE display_name = 'Seller'), 'ascending active',  '',          'VEHICLES',     'ASCENDING',  'ACTIVE',    now() - interval '1 hour',    now() + interval '5 minutes',  0,        3,              NULL,     NULL,         NULL,                                        NULL               ),
  (gen_random_uuid(), (SELECT id FROM users WHERE display_name = 'Seller'), 'same bidder',       '',          'HOME',         'ASCENDING',  'ACTIVE',    now() - interval '1 hour',    now() + interval '1 day',      0,        2,              NULL,     NULL,         NULL,                                        NULL               ),
  (gen_random_uuid(), (SELECT id FROM users WHERE display_name = 'Seller'), 'descending active', '',          'ELECTRONICS',  'DESCENDING', 'ACTIVE',    now() - interval '1 hour',    now() + interval '15 seconds', 0,        0,              NULL,     NULL,         NULL,                                        NULL               ),
  (gen_random_uuid(), (SELECT id FROM users WHERE display_name = 'Seller'), 'sealed active',     '',          'EQUIPMENT',    'SEALED',     'ACTIVE',    now() - interval '1 hour',    now() + interval '5 minutes',  0,        2,              NULL,     NULL,         NULL,                                        NULL               ),
  (gen_random_uuid(), (SELECT id FROM users WHERE display_name = 'Seller'), 'cancelled',         '',          'OTHER',        'ASCENDING',  'CANCELLED', now() + interval '3 days',    now() + interval '4 days',     0,        1,              NULL,     now(),        (SELECT id FROM users WHERE role = 'ADMIN'), 'Reason'           ),
  (gen_random_uuid(), (SELECT id FROM users WHERE display_name = 'Seller'), 'ending',            '',          'OTHER',        'DESCENDING', 'ACTIVE',    now() - interval '3 days',    now(),                         0,        1,              NULL,     NULL,         NULL,                                        NULL               );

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

  (gen_random_uuid(), (SELECT id FROM auctions WHERE title = 'ending'),           (SELECT id FROM users WHERE display_name = 'Bidder'),  'BID',      10000,        1,        now() - interval '1 day'     );

UPDATE auctions
SET highest_offer_id = (
    SELECT o.id
    FROM offers o
    WHERE o.auction_id = auctions.id AND
          o.sequence = auctions.offer_sequence
)
WHERE offer_sequence > 0 AND type NOT IN ('SEALED');

INSERT INTO watches
  (user_id,                                               auction_id,                                                  created_at) VALUES
  ((SELECT id FROM users WHERE display_name = 'Watcher'), (SELECT id FROM auctions WHERE title = 'scheduled'),         now()     ),
  ((SELECT id FROM users WHERE display_name = 'Blocked'), (SELECT id FROM auctions WHERE title = 'scheduled'),         now()     ),
  ((SELECT id FROM users WHERE display_name = 'Watcher'), (SELECT id FROM auctions WHERE title = 'ascending active'),  now()     ),
  ((SELECT id FROM users WHERE display_name = 'Bidder'),  (SELECT id FROM auctions WHERE title = 'ascending active'),  now()     ),
  ((SELECT id FROM users WHERE display_name = 'Watcher'), (SELECT id FROM auctions WHERE title = 'descending active'), now()     ),
  ((SELECT id FROM users WHERE display_name = 'Bidder2'), (SELECT id FROM auctions WHERE title = 'descending active'), now()     ),
  ((SELECT id FROM users WHERE display_name = 'Watcher'), (SELECT id FROM auctions WHERE title = 'cancelled'),         now()     );

INSERT INTO push_subscriptions
  (id,                user_id,                                               endpoint, p256dh, auth, device_label,   created_at) VALUES
  (gen_random_uuid(), (SELECT id FROM users WHERE display_name = 'Watcher'), '',       '',     '',   'Smart fridge', now()     );

INSERT INTO auction_price_configs
  (auction_id, starting_price_cents, increment_cents, floor_price_cents, decrement_cents, step_seconds, minimum_offer_cents)
SELECT id,
       CASE WHEN type IN ('ASCENDING', 'DESCENDING') THEN 10000 ELSE NULL END,
       CASE WHEN type = 'ASCENDING' THEN 500 ELSE NULL END,
       CASE WHEN type = 'DESCENDING' THEN 5000 ELSE NULL END,
       CASE WHEN type = 'DESCENDING' THEN 500 ELSE NULL END,
       CASE WHEN type = 'DESCENDING' THEN 30 ELSE NULL END,
       CASE WHEN type = 'SEALED' THEN 10000 ELSE NULL END
FROM auctions
WHERE title IN ('scheduled', 'starting', 'ascending active', 'same bidder', 'descending active', 'sealed active', 'cancelled', 'ending');
