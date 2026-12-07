-- For local testing

INSERT INTO users
 (id,                                     email,                 display_name, password_hash, role    ) VALUES
 ('00000000-0000-0000-0000-000000000001', 'admin@example.com',   'Admin',      'HASH',        'ADMIN' ),
 ('00000000-0000-0000-0000-000000000002', 'seller@example.com',  'Seller',     'HASH',        'MEMBER'),
 ('00000000-0000-0000-0000-000000000003', 'bidder@example.com',  'Bidder',     'HASH',        'MEMBER'),
 ('00000000-0000-0000-0000-000000000004', 'bidder2@example.com', 'Bidder2',    'HASH',        'MEMBER');

INSERT INTO auctions
 (id,                                     seller_id,                              title,    description,        category,       type,         state,       start_at,                      end_at,                    revision, offer_sequence, ended_at,                  cancelled_at, cancelled_by,                           cancellation_reason) VALUES
 ('10000000-0000-0000-0000-000000000001', '00000000-0000-0000-0000-000000000002', 'Item 1', 'Some description', 'COLLECTIBLES', 'ASCENDING',  'SCHEDULED', now() + interval '1 day',      now() + interval '2 days', 1,        0,              NULL,                      NULL,         NULL,                                   NULL               ),
 ('10000000-0000-0000-0000-000000000002', '00000000-0000-0000-0000-000000000002', 'Item 2', 'Some description', 'VEHICLES',     'ASCENDING',  'ACTIVE',    now() - interval '1 hour',     now() + interval '1 day',  3,        2,              NULL,                      NULL,         NULL,                                   NULL               ),
 ('10000000-0000-0000-0000-000000000003', '00000000-0000-0000-0000-000000000002', 'Item 3', 'Some description', 'ELECTRONICS',  'DESCENDING', 'ACTIVE',    now() - interval '30 minutes', now() + interval '1 day',  1,        0,              NULL,                      NULL,         NULL,                                   NULL               ),
 ('10000000-0000-0000-0000-000000000004', '00000000-0000-0000-0000-000000000002', 'Item 4', 'Some description', 'HOME',         'SEALED',     'ACTIVE',    now() - interval '1 hour',     now() + interval '1 day',  2,        1,              NULL,                      NULL,         NULL,                                   NULL               ),
 ('10000000-0000-0000-0000-000000000005', '00000000-0000-0000-0000-000000000002', 'Item 5', 'Some description', 'OTHER',        'ASCENDING',  'CANCELLED', now() + interval '3 days',     now() + interval '4 days', 2,        0,              NULL,                      now(),        '00000000-0000-0000-0000-000000000001', 'Reason'           ),
 ('10000000-0000-0000-0000-000000000006', '00000000-0000-0000-0000-000000000002', 'Item 6', 'Some description', 'OTHER',        'DESCENDING', 'ENDED',     now() - interval '3 days',     now() - interval '2 days', 3,        1,              now() - interval '2 days', NULL,         NULL,                                   NULL               );
