const http = require('http');
const fs = require('fs');
const path = require('path');
const crypto = require('crypto');

const PORT = 8080;
const ROOT_DIR = __dirname;

const MIME_TYPES = {
  '.html': 'text/html; charset=utf-8',
  '.css': 'text/css; charset=utf-8',
  '.js': 'application/javascript; charset=utf-8',
  '.json': 'application/json; charset=utf-8',
  '.png': 'image/png',
  '.jpg': 'image/jpeg',
  '.jpeg': 'image/jpeg',
  '.webp': 'image/webp',
  '.svg': 'image/svg+xml',
  '.ico': 'image/x-icon'
};

// --- In-memory state matching AuctionHub OpenAPI v1.0.0 ---
const users = [
  {
    id: '11111111-1111-4111-8111-111111111111',
    email: 'admin@auctionhub.local',
    displayName: 'Admin User',
    password: 'password1234',
    role: 'ADMIN',
    blockedAt: null,
    createdAt: '2026-12-01T10:00:00Z'
  },
  {
    id: '22222222-2222-4222-8222-222222222222',
    email: 'alice@auctionhub.local',
    displayName: 'Alice Seller',
    password: 'password1234',
    role: 'MEMBER',
    blockedAt: null,
    createdAt: '2026-12-02T10:00:00Z'
  },
  {
    id: '33333333-3333-4333-8333-333333333333',
    email: 'bob@auctionhub.local',
    displayName: 'Bob Bidder',
    password: 'password1234',
    role: 'MEMBER',
    blockedAt: null,
    createdAt: '2026-12-03T10:00:00Z'
  }
];

const sessions = new Map();
const idempotencyStore = new Map();
const sseClients = new Set();

const auctions = [
  {
    id: 'aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa1',
    seller: { id: '22222222-2222-4222-8222-222222222222', displayName: 'Alice Seller' },
    title: 'Vintage Mechanical Camera',
    description: 'Clean 35mm rangefinder camera with 50mm f/2 lens and leather case.',
    category: 'ELECTRONICS',
    type: 'ASCENDING',
    state: 'ACTIVE',
    revision: 2,
    startAt: '2026-12-08T12:00:00Z',
    endAt: '2026-12-15T18:00:00Z',
    createdAt: '2026-12-07T09:00:00Z',
    pricing: {
      startingPriceCents: 10000,
      incrementCents: 500
    },
    currentPriceCents: 12500,
    minimumBidCents: 13000,
    nextPriceChangeAt: null,
    images: [
      { id: 'img-00000001-0000-4000-8000-000000000001', url: 'https://placehold.co/800x500?text=Camera+Front+View' },
      { id: 'img-00000002-0000-4000-8000-000000000002', url: 'https://placehold.co/800x500?text=Camera+Lens+Detail' },
      { id: 'img-00000003-0000-4000-8000-000000000003', url: 'https://placehold.co/800x500?text=Camera+Top+Controls' },
      { id: 'img-00000004-0000-4000-8000-000000000004', url: 'https://placehold.co/800x500?text=Camera+Leather+Case' },
      { id: 'img-00000005-0000-4000-8000-000000000005', url: 'https://placehold.co/800x500?text=Camera+Accessories' }
    ],
    cancellationReason: null,
    result: null
  },
  {
    id: 'aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa2',
    seller: { id: '22222222-2222-4222-8222-222222222222', displayName: 'Alice Seller' },
    title: 'Industrial Espresso Machine',
    description: 'Dual-boiler commercial espresso unit, freshly serviced.',
    category: 'HOME',
    type: 'DESCENDING',
    state: 'ACTIVE',
    revision: 1,
    startAt: '2026-12-08T10:00:00Z',
    endAt: '2026-12-12T20:00:00Z',
    createdAt: '2026-12-07T11:00:00Z',
    pricing: {
      startingPriceCents: 90000,
      floorPriceCents: 45000,
      decrementCents: 2500,
      stepSeconds: 3600
    },
    currentPriceCents: 80000,
    minimumBidCents: null,
    nextPriceChangeAt: '2026-12-09T15:00:00Z',
    images: [],
    cancellationReason: null,
    result: null
  },
  {
    id: 'aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa3',
    seller: { id: '11111111-1111-4111-8111-111111111111', displayName: 'Admin User' },
    title: 'Rare First Edition Sci-Fi Book',
    description: 'Hardcover first printing with original dust jacket.',
    category: 'COLLECTIBLES',
    type: 'SEALED',
    state: 'ACTIVE',
    revision: 1,
    startAt: '2026-12-08T08:00:00Z',
    endAt: '2026-12-14T18:00:00Z',
    createdAt: '2026-12-06T14:00:00Z',
    pricing: {
      minimumOfferCents: 5000
    },
    currentPriceCents: null,
    minimumBidCents: 5000,
    nextPriceChangeAt: null,
    images: [],
    cancellationReason: null,
    result: null
  },
  {
    id: 'aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa4',
    seller: { id: '22222222-2222-4222-8222-222222222222', displayName: 'Alice Seller' },
    title: 'Unpublished Draft Studio Monitor Pair',
    description: 'Draft listing ready to review and publish.',
    category: 'ELECTRONICS',
    type: 'ASCENDING',
    state: 'DRAFT',
    revision: 0,
    startAt: '2026-12-11T10:00:00Z',
    endAt: '2026-12-18T10:00:00Z',
    createdAt: '2026-12-09T08:00:00Z',
    pricing: {
      startingPriceCents: 20000,
      incrementCents: 1000
    },
    currentPriceCents: 20000,
    minimumBidCents: 20000,
    nextPriceChangeAt: null,
    images: [],
    cancellationReason: null,
    result: null
  }
];

// Offers keyed by auctionId -> array of { id, auctionId, bidderId, kind, amountCents, sequence, acceptedAt }
const offersByAuction = new Map([
  [
    'aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa1',
    [
      {
        id: 'bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbb1',
        auctionId: 'aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa1',
        bidderId: '33333333-3333-4333-8333-333333333333',
        kind: 'BID',
        amountCents: 10000,
        sequence: 1,
        acceptedAt: '2026-12-08T12:15:00Z'
      },
      {
        id: 'bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbb2',
        auctionId: 'aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa1',
        bidderId: '33333333-3333-4333-8333-333333333333',
        kind: 'BID',
        amountCents: 12500,
        sequence: 2,
        acceptedAt: '2026-12-08T14:20:00Z'
      }
    ]
  ]
]);

// Watchlist keyed by userId -> Set of auctionIds
const watchlistByUser = new Map([
  ['33333333-3333-4333-8333-333333333333', new Set(['aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa1'])]
]);

// Notifications keyed by userId -> array of Notification objects
const notificationsByUser = new Map([
  [
    '33333333-3333-4333-8333-333333333333',
    [
      {
        id: 'cccccccc-cccc-4ccc-8ccc-ccccccccccc1',
        type: 'BID_ACCEPTED',
        auctionId: 'aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa1',
        title: 'Bid Accepted',
        body: 'Your bid of $125.00 on Vintage Mechanical Camera is currently leading.',
        createdAt: '2026-12-08T14:20:00Z',
        readAt: null
      }
    ]
  ],
  [
    '22222222-2222-4222-8222-222222222222',
    [
      {
        id: 'cccccccc-cccc-4ccc-8ccc-ccccccccccc2',
        type: 'NEW_BID',
        auctionId: 'aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa1',
        title: 'New Bid Placed',
        body: 'A new bid of $125.00 was placed on Vintage Mechanical Camera.',
        createdAt: '2026-12-08T14:20:00Z',
        readAt: null
      }
    ]
  ]
]);

const pushSubscriptionsByUser = new Map();

const auditRecords = [
  {
    id: 'dddddddd-dddd-4ddd-8ddd-ddddddddddd1',
    actorId: '22222222-2222-4222-8222-222222222222',
    auctionId: 'aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa1',
    targetUserId: null,
    action: 'PUBLISHED',
    reason: null,
    createdAt: '2026-12-07T09:05:00Z'
  },
  {
    id: 'dddddddd-dddd-4ddd-8ddd-ddddddddddd2',
    actorId: '33333333-3333-4333-8333-333333333333',
    auctionId: 'aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa1',
    targetUserId: null,
    action: 'OFFER_ACCEPTED',
    reason: null,
    createdAt: '2026-12-08T14:20:00Z'
  }
];

function nowIso() {
  return new Date().toISOString();
}

function makeUuid() {
  return crypto.randomUUID();
}

function sendJson(res, statusCode, payload, extraHeaders) {
  const body = JSON.stringify(payload);
  const headers = Object.assign(
    {
      'Content-Type': 'application/json; charset=utf-8',
      'Content-Length': Buffer.byteLength(body)
    },
    extraHeaders || {}
  );
  res.writeHead(statusCode, headers);
  res.end(body);
}

function sendEmpty(res, statusCode, extraHeaders) {
  res.writeHead(statusCode, extraHeaders || {});
  res.end();
}

function sendError(res, statusCode, code, message, details) {
  const errorObj = {
    code: code,
    message: message,
    requestId: makeUuid()
  };
  if (details !== undefined) {
    errorObj.details = details;
  }
  sendJson(res, statusCode, {
    error: errorObj,
    serverTime: nowIso()
  });
}

function readJsonBody(req) {
  return new Promise((resolve, reject) => {
    let raw = '';
    req.on('data', (chunk) => {
      raw += chunk;
    });
    req.on('end', () => {
      if (!raw || !raw.trim()) {
        resolve({});
        return;
      }
      try {
        resolve(JSON.parse(raw));
      } catch (err) {
        reject(new Error('Invalid JSON body'));
      }
    });
    req.on('error', (err) => {
      reject(err);
    });
  });
}

function parseCookies(req) {
  const header = req.headers.cookie || '';
  const result = {};
  const parts = header.split(';');
  for (const part of parts) {
    const idx = part.indexOf('=');
    if (idx > 0) {
      const key = part.slice(0, idx).trim();
      const val = part.slice(idx + 1).trim();
      result[key] = decodeURIComponent(val);
    }
  }
  return result;
}

function getAuthContext(req) {
  const cookies = parseCookies(req);
  const token = cookies.auctionhub_session;
  if (!token) {
    return null;
  }
  const session = sessions.get(token);
  if (!session) {
    return null;
  }
  const user = users.find((u) => u.id === session.userId);
  if (!user) {
    return null;
  }
  return { token: token, session: session, user: user };
}

function requireAuth(req, res) {
  const ctx = getAuthContext(req);
  if (!ctx) {
    sendError(res, 401, 'UNAUTHENTICATED', 'Authentication is required.');
    return null;
  }
  if (ctx.user.blockedAt) {
    sendError(res, 403, 'ACCOUNT_BLOCKED', 'This account has been blocked.');
    return null;
  }
  return ctx;
}

function requireCsrf(req, res, authCtx) {
  const headerToken = req.headers['x-csrf-token'];
  if (!headerToken || headerToken !== authCtx.session.csrfToken) {
    sendError(res, 403, 'CSRF_INVALID', 'Missing or invalid X-CSRF-Token header.');
    return false;
  }
  return true;
}

function requireAdmin(req, res) {
  const ctx = requireAuth(req, res);
  if (!ctx) {
    return null;
  }
  if (ctx.user.role !== 'ADMIN') {
    sendError(res, 403, 'FORBIDDEN', 'Administrator role required.');
    return null;
  }
  return ctx;
}

function toPublicUser(user) {
  return {
    id: user.id,
    email: user.email,
    displayName: user.displayName,
    role: user.role
  };
}

function isWatchingAuction(userId, auctionId) {
  if (!userId) {
    return false;
  }
  const set = watchlistByUser.get(userId);
  return set ? set.has(auctionId) : false;
}

function toPublicAuction(auction, viewerId) {
  return {
    id: auction.id,
    seller: auction.seller,
    title: auction.title,
    category: auction.category,
    type: auction.type,
    state: auction.state,
    revision: auction.revision,
    startAt: auction.startAt,
    endAt: auction.endAt,
    createdAt: auction.createdAt,
    currentPriceCents: auction.currentPriceCents,
    minimumBidCents: auction.minimumBidCents,
    nextPriceChangeAt: auction.nextPriceChangeAt,
    images: auction.images,
    isWatching: isWatchingAuction(viewerId, auction.id),
    serverTime: nowIso()
  };
}

function toFullAuction(auction, viewerId) {
  return {
    id: auction.id,
    seller: auction.seller,
    title: auction.title,
    description: auction.description,
    category: auction.category,
    type: auction.type,
    state: auction.state,
    revision: auction.revision,
    startAt: auction.startAt,
    endAt: auction.endAt,
    createdAt: auction.createdAt,
    pricing: auction.pricing,
    currentPriceCents: auction.currentPriceCents,
    minimumBidCents: auction.minimumBidCents,
    nextPriceChangeAt: auction.nextPriceChangeAt,
    images: auction.images,
    isWatching: isWatchingAuction(viewerId, auction.id),
    cancellationReason: auction.cancellationReason,
    result: auction.result,
    serverTime: nowIso()
  };
}

function paginateItems(items, limitParam, cursorParam) {
  let limit = 20;
  if (limitParam !== null && limitParam !== '') {
    const parsed = Number(limitParam);
    if (!Number.isInteger(parsed) || parsed < 1 || parsed > 100) {
      return { error: 'limit must be an integer between 1 and 100' };
    }
    limit = parsed;
  }

  let offset = 0;
  if (cursorParam) {
    try {
      const decoded = JSON.parse(Buffer.from(cursorParam, 'base64url').toString('utf8'));
      if (typeof decoded.offset !== 'number' || decoded.offset < 0) {
        return { error: 'Invalid cursor' };
      }
      offset = decoded.offset;
    } catch (err) {
      return { error: 'Invalid cursor' };
    }
  }

  const slice = items.slice(offset, offset + limit);
  const nextOffset = offset + limit;
  const nextCursor = nextOffset < items.length
    ? Buffer.from(JSON.stringify({ offset: nextOffset })).toString('base64url')
    : null;

  return { items: slice, nextCursor: nextCursor };
}

function pushNotification(userId, type, auctionId, title, body) {
  if (!notificationsByUser.has(userId)) {
    notificationsByUser.set(userId, []);
  }
  notificationsByUser.get(userId).unshift({
    id: makeUuid(),
    type: type,
    auctionId: auctionId,
    title: title,
    body: body,
    createdAt: nowIso(),
    readAt: null
  });
}

function broadcastSse(eventName, dataObj) {
  const payload = 'event: ' + eventName + '\n' + 'data: ' + JSON.stringify(dataObj) + '\n\n';
  for (const client of sseClients) {
    try {
      client.res.write(payload);
    } catch (err) {
      sseClients.delete(client);
    }
  }
}

function createSessionForUser(user) {
  const token = crypto.randomBytes(24).toString('hex');
  const csrfToken = crypto.randomBytes(24).toString('hex');
  const now = new Date();
  const expires = new Date(now.getTime() + 7 * 24 * 60 * 60 * 1000);
  const sessionRecord = {
    id: makeUuid(),
    userId: user.id,
    csrfToken: csrfToken,
    deviceLabel: 'Web Browser Session',
    createdAt: now.toISOString(),
    expiresAt: expires.toISOString()
  };
  sessions.set(token, sessionRecord);
  return { token: token, session: sessionRecord };
}

function buildSessionCookieHeader(token) {
  return 'auctionhub_session=' + token + '; Path=/; Max-Age=604800; HttpOnly; SameSite=Lax';
}

function clearSessionCookieHeader() {
  return 'auctionhub_session=; Path=/; Max-Age=0; HttpOnly; SameSite=Lax';
}

function filterAuctionsList(list, query) {
  const q = (query.get('q') || '').trim().toLowerCase();
  const category = query.get('category') || '';
  const type = query.get('type') || '';
  const state = query.get('state') || '';

  return list.filter((auc) => {
    if (q) {
      const titleMatch = (auc.title || '').toLowerCase().includes(q);
      const descMatch = (auc.description || '').toLowerCase().includes(q);
      if (!titleMatch && !descMatch) {
        return false;
      }
    }
    if (category && auc.category !== category) {
      return false;
    }
    if (type && auc.type !== type) {
      return false;
    }
    if (state && auc.state !== state) {
      return false;
    }
    return true;
  });
}

function checkIdempotency(userId, method, routePath, idempotencyKey, body) {
  if (!idempotencyKey) {
    return { errorStatus: 400, errorCode: 'MISSING_IDEMPOTENCY_KEY', errorMessage: 'Idempotency-Key header is required.' };
  }
  const compositeKey = userId + ':' + idempotencyKey;
  const bodyHash = crypto.createHash('sha256').update(method + ':' + routePath + ':' + JSON.stringify(body)).digest('hex');
  const existing = idempotencyStore.get(compositeKey);
  if (existing) {
    if (existing.bodyHash !== bodyHash) {
      return { errorStatus: 409, errorCode: 'IDEMPOTENCY_CONFLICT', errorMessage: 'Idempotency-Key was reused with a different request.' };
    }
    return { replay: existing };
  }
  return { compositeKey: compositeKey, bodyHash: bodyHash };
}

function saveIdempotencyResult(compositeKey, bodyHash, statusCode, responseBody) {
  idempotencyStore.set(compositeKey, {
    bodyHash: bodyHash,
    statusCode: statusCode,
    responseBody: responseBody
  });
}

async function handleApi(req, res, urlObj) {
  const method = req.method;
  const pathname = urlObj.pathname;
  const query = urlObj.searchParams;

  // --- Health ---
  if (method === 'GET' && (pathname === '/api/v1/health/live' || pathname === '/api/v1/health/ready')) {
    sendJson(res, 200, { status: 'ok', serverTime: nowIso() });
    return;
  }

  // --- Auth: Register ---
  if (method === 'POST' && pathname === '/api/v1/auth/register') {
    let body;
    try {
      body = await readJsonBody(req);
    } catch (err) {
      sendError(res, 400, 'VALIDATION_ERROR', 'Invalid JSON body.');
      return;
    }

    const email = (body.email || '').trim().toLowerCase();
    const displayName = (body.displayName || '').trim();
    const password = body.password || '';

    if (!email || !email.includes('@') || displayName.length < 2 || displayName.length > 50 || password.length < 12 || password.length > 128) {
      sendError(res, 400, 'VALIDATION_ERROR', 'Email, displayName (2-50 chars), and password (12-128 chars) are required.');
      return;
    }

    const duplicate = users.find((u) => u.email === email);
    if (duplicate) {
      sendError(res, 409, 'EMAIL_EXISTS', 'An account with this email already exists.');
      return;
    }

    const newUser = {
      id: makeUuid(),
      email: email,
      displayName: displayName,
      password: password,
      role: 'MEMBER',
      blockedAt: null,
      createdAt: nowIso()
    };
    users.push(newUser);

    const created = createSessionForUser(newUser);
    sendJson(
      res,
      201,
      {
        user: toPublicUser(newUser),
        csrfToken: created.session.csrfToken,
        serverTime: nowIso()
      },
      { 'Set-Cookie': buildSessionCookieHeader(created.token) }
    );
    return;
  }

  // --- Auth: Login ---
  if (method === 'POST' && pathname === '/api/v1/auth/login') {
    let body;
    try {
      body = await readJsonBody(req);
    } catch (err) {
      sendError(res, 400, 'VALIDATION_ERROR', 'Invalid JSON body.');
      return;
    }

    const email = (body.email || '').trim().toLowerCase();
    const password = body.password || '';

    if (!email || !password) {
      sendError(res, 400, 'VALIDATION_ERROR', 'Email and password are required.');
      return;
    }

    const user = users.find((u) => u.email === email && u.password === password);
    if (!user) {
      sendError(res, 401, 'UNAUTHENTICATED', 'Invalid email or password.');
      return;
    }
    if (user.blockedAt) {
      sendError(res, 403, 'ACCOUNT_BLOCKED', 'This account has been blocked.');
      return;
    }

    const created = createSessionForUser(user);
    sendJson(
      res,
      200,
      {
        user: toPublicUser(user),
        csrfToken: created.session.csrfToken,
        serverTime: nowIso()
      },
      { 'Set-Cookie': buildSessionCookieHeader(created.token) }
    );
    return;
  }

  // --- Auth: Session ---
  if (method === 'GET' && pathname === '/api/v1/auth/session') {
    const authCtx = requireAuth(req, res);
    if (!authCtx) {
      return;
    }
    sendJson(res, 200, {
      user: toPublicUser(authCtx.user),
      csrfToken: authCtx.session.csrfToken,
      serverTime: nowIso()
    });
    return;
  }

  if (method === 'DELETE' && pathname === '/api/v1/auth/session') {
    const authCtx = requireAuth(req, res);
    if (!authCtx) {
      return;
    }
    if (!requireCsrf(req, res, authCtx)) {
      return;
    }
    sessions.delete(authCtx.token);
    sendEmpty(res, 204, { 'Set-Cookie': clearSessionCookieHeader() });
    return;
  }

  // --- Sessions ---
  if (method === 'GET' && pathname === '/api/v1/sessions') {
    const authCtx = requireAuth(req, res);
    if (!authCtx) {
      return;
    }
    const userSessions = [];
    for (const [tok, sess] of sessions.entries()) {
      if (sess.userId === authCtx.user.id) {
        userSessions.push({
          id: sess.id,
          deviceLabel: sess.deviceLabel,
          createdAt: sess.createdAt,
          expiresAt: sess.expiresAt,
          isCurrent: tok === authCtx.token
        });
      }
    }
    const page = paginateItems(userSessions, query.get('limit'), query.get('cursor'));
    if (page.error) {
      sendError(res, 400, 'INVALID_CURSOR', page.error);
      return;
    }
    sendJson(res, 200, {
      items: page.items,
      nextCursor: page.nextCursor,
      serverTime: nowIso()
    });
    return;
  }

  const sessionDeleteMatch = pathname.match(/^\/api\/v1\/sessions\/([^/]+)$/);
  if (method === 'DELETE' && sessionDeleteMatch) {
    const authCtx = requireAuth(req, res);
    if (!authCtx) {
      return;
    }
    if (!requireCsrf(req, res, authCtx)) {
      return;
    }
    const targetSessionId = sessionDeleteMatch[1];
    let removedCurrent = false;
    for (const [tok, sess] of sessions.entries()) {
      if (sess.id === targetSessionId) {
        if (sess.userId !== authCtx.user.id) {
          sendError(res, 403, 'FORBIDDEN', 'Cannot revoke another user session.');
          return;
        }
        sessions.delete(tok);
        if (tok === authCtx.token) {
          removedCurrent = true;
        }
      }
    }
    const headers = removedCurrent ? { 'Set-Cookie': clearSessionCookieHeader() } : {};
    sendEmpty(res, 204, headers);
    return;
  }

  // --- Auctions: List Public ---
  if (method === 'GET' && pathname === '/api/v1/auctions') {
    const authCtx = getAuthContext(req);
    const viewerId = authCtx ? authCtx.user.id : null;
    const explicitState = query.get('state');

    let visible = auctions.filter((a) => a.state !== 'DRAFT');
    if (!explicitState) {
      visible = visible.filter((a) => a.state === 'SCHEDULED' || a.state === 'ACTIVE');
    }

    const filtered = filterAuctionsList(visible, query);
    const page = paginateItems(filtered, query.get('limit'), query.get('cursor'));
    if (page.error) {
      sendError(res, 400, 'INVALID_CURSOR', page.error);
      return;
    }

    sendJson(res, 200, {
      items: page.items.map((a) => toPublicAuction(a, viewerId)),
      nextCursor: page.nextCursor,
      serverTime: nowIso()
    });
    return;
  }

  // --- Auctions: Create Draft ---
  if (method === 'POST' && pathname === '/api/v1/auctions') {
    const authCtx = requireAuth(req, res);
    if (!authCtx) {
      return;
    }
    if (!requireCsrf(req, res, authCtx)) {
      return;
    }

    let body;
    try {
      body = await readJsonBody(req);
    } catch (err) {
      sendError(res, 400, 'VALIDATION_ERROR', 'Invalid JSON body.');
      return;
    }

    const validTypes = ['ASCENDING', 'DESCENDING', 'SEALED'];
    if (!validTypes.includes(body.type)) {
      sendError(res, 400, 'VALIDATION_ERROR', 'Auction type must be ASCENDING, DESCENDING, or SEALED.');
      return;
    }

    const pricing = body.pricing || null;
    let initialPrice = null;
    let minBid = null;
    if (pricing) {
      if (body.type === 'ASCENDING') {
        initialPrice = pricing.startingPriceCents;
        minBid = pricing.startingPriceCents;
      } else if (body.type === 'DESCENDING') {
        initialPrice = pricing.startingPriceCents;
      } else if (body.type === 'SEALED') {
        minBid = pricing.minimumOfferCents;
      }
    }

    const draft = {
      id: makeUuid(),
      seller: { id: authCtx.user.id, displayName: authCtx.user.displayName },
      title: body.title || null,
      description: body.description || null,
      category: body.category || null,
      type: body.type,
      state: 'DRAFT',
      revision: 0,
      startAt: body.startAt || null,
      endAt: body.endAt || null,
      createdAt: nowIso(),
      pricing: pricing,
      currentPriceCents: initialPrice,
      minimumBidCents: minBid,
      nextPriceChangeAt: null,
      images: [],
      cancellationReason: null,
      result: null
    };
    auctions.unshift(draft);

    sendJson(res, 201, toFullAuction(draft, authCtx.user.id));
    return;
  }

  // --- Personal Activity: /me/auctions ---
  if (method === 'GET' && pathname === '/api/v1/me/auctions') {
    const authCtx = requireAuth(req, res);
    if (!authCtx) {
      return;
    }

    const scope = query.get('scope');
    if (!['selling', 'participating', 'watching'].includes(scope)) {
      sendError(res, 400, 'VALIDATION_ERROR', 'scope must be selling, participating, or watching.');
      return;
    }

    let scopedList = [];
    if (scope === 'selling') {
      scopedList = auctions.filter((a) => a.seller.id === authCtx.user.id);
    } else if (scope === 'participating') {
      scopedList = auctions.filter((a) => {
        const offers = offersByAuction.get(a.id) || [];
        return offers.some((o) => o.bidderId === authCtx.user.id);
      });
    } else if (scope === 'watching') {
      const watchSet = watchlistByUser.get(authCtx.user.id) || new Set();
      scopedList = auctions.filter((a) => watchSet.has(a.id));
    }

    const filtered = filterAuctionsList(scopedList, query);
    const page = paginateItems(filtered, query.get('limit'), query.get('cursor'));
    if (page.error) {
      sendError(res, 400, 'INVALID_CURSOR', page.error);
      return;
    }

    sendJson(res, 200, {
      items: page.items.map((a) => toFullAuction(a, authCtx.user.id)),
      nextCursor: page.nextCursor,
      serverTime: nowIso()
    });
    return;
  }

  // --- Single Auction Routes: /auctions/{id} ---
  const auctionMatch = pathname.match(/^\/api\/v1\/auctions\/([^/]+)$/);
  if (auctionMatch) {
    const auctionId = auctionMatch[1];
    const auction = auctions.find((a) => a.id === auctionId);
    const authCtx = getAuthContext(req);
    const viewerId = authCtx ? authCtx.user.id : null;

    if (method === 'GET') {
      if (!auction) {
        sendError(res, 404, 'NOT_FOUND', 'Auction not found.');
        return;
      }
      const isOwner = viewerId && auction.seller.id === viewerId;
      const isAdmin = authCtx && authCtx.user.role === 'ADMIN';
      if (auction.state === 'DRAFT' && !isOwner && !isAdmin) {
        sendError(res, 404, 'NOT_FOUND', 'Auction not found.');
        return;
      }
      // Return full detail for owner/admin or any signed-in detail view so description & pricing are available
      if (isOwner || isAdmin || viewerId) {
        sendJson(res, 200, toFullAuction(auction, viewerId));
      } else {
        sendJson(res, 200, toPublicAuction(auction, null));
      }
      return;
    }

    if (method === 'PATCH') {
      const reqAuth = requireAuth(req, res);
      if (!reqAuth) {
        return;
      }
      if (!requireCsrf(req, res, reqAuth)) {
        return;
      }
      if (!auction) {
        sendError(res, 404, 'NOT_FOUND', 'Auction not found.');
        return;
      }
      if (auction.seller.id !== reqAuth.user.id) {
        sendError(res, 403, 'FORBIDDEN', 'Only the seller may edit this draft.');
        return;
      }
      if (auction.state !== 'DRAFT') {
        sendError(res, 409, 'INVALID_STATE', 'Only DRAFT auctions can be edited.');
        return;
      }

      let body;
      try {
        body = await readJsonBody(req);
      } catch (err) {
        sendError(res, 400, 'VALIDATION_ERROR', 'Invalid JSON body.');
        return;
      }

      if (Object.prototype.hasOwnProperty.call(body, 'type')) {
        sendError(res, 400, 'VALIDATION_ERROR', 'Auction type cannot be modified.');
        return;
      }

      if (Object.prototype.hasOwnProperty.call(body, 'title')) {
        auction.title = body.title;
      }
      if (Object.prototype.hasOwnProperty.call(body, 'description')) {
        auction.description = body.description;
      }
      if (Object.prototype.hasOwnProperty.call(body, 'category')) {
        auction.category = body.category;
      }
      if (Object.prototype.hasOwnProperty.call(body, 'startAt')) {
        auction.startAt = body.startAt;
      }
      if (Object.prototype.hasOwnProperty.call(body, 'endAt')) {
        auction.endAt = body.endAt;
      }
      if (Object.prototype.hasOwnProperty.call(body, 'pricing')) {
        auction.pricing = body.pricing;
        if (body.pricing) {
          if (auction.type === 'ASCENDING') {
            auction.currentPriceCents = body.pricing.startingPriceCents;
            auction.minimumBidCents = body.pricing.startingPriceCents;
          } else if (auction.type === 'DESCENDING') {
            auction.currentPriceCents = body.pricing.startingPriceCents;
          } else if (auction.type === 'SEALED') {
            auction.minimumBidCents = body.pricing.minimumOfferCents;
          }
        }
      }

      sendJson(res, 200, toFullAuction(auction, reqAuth.user.id));
      return;
    }

    if (method === 'DELETE') {
      const reqAuth = requireAuth(req, res);
      if (!reqAuth) {
        return;
      }
      if (!requireCsrf(req, res, reqAuth)) {
        return;
      }
      if (!auction) {
        sendError(res, 404, 'NOT_FOUND', 'Auction not found.');
        return;
      }
      if (auction.seller.id !== reqAuth.user.id) {
        sendError(res, 403, 'FORBIDDEN', 'Only the seller may delete this draft.');
        return;
      }
      if (auction.state !== 'DRAFT') {
        sendError(res, 409, 'INVALID_STATE', 'Only DRAFT auctions can be deleted.');
        return;
      }
      const idx = auctions.indexOf(auction);
      if (idx >= 0) {
        auctions.splice(idx, 1);
      }
      sendEmpty(res, 204);
      return;
    }
  }

  // --- Publish Auction: POST /auctions/{id}/publish ---
  const publishMatch = pathname.match(/^\/api\/v1\/auctions\/([^/]+)\/publish$/);
  if (method === 'POST' && publishMatch) {
    const reqAuth = requireAuth(req, res);
    if (!reqAuth) {
      return;
    }
    if (!requireCsrf(req, res, reqAuth)) {
      return;
    }
    const auction = auctions.find((a) => a.id === publishMatch[1]);
    if (!auction) {
      sendError(res, 404, 'NOT_FOUND', 'Auction not found.');
      return;
    }
    if (auction.seller.id !== reqAuth.user.id) {
      sendError(res, 403, 'FORBIDDEN', 'Only the seller may publish this auction.');
      return;
    }
    if (auction.state !== 'DRAFT') {
      sendError(res, 409, 'INVALID_STATE', 'Auction is already published or closed.');
      return;
    }
    if (!auction.title || !auction.category || !auction.startAt || !auction.endAt || !auction.pricing) {
      sendError(res, 400, 'VALIDATION_ERROR', 'Title, category, startAt, endAt, and pricing are required before publishing.');
      return;
    }

    const startMs = Date.parse(auction.startAt);
    const endMs = Date.parse(auction.endAt);
    if (Number.isNaN(startMs) || Number.isNaN(endMs) || endMs <= startMs) {
      sendError(res, 400, 'VALIDATION_ERROR', 'endAt must be after startAt.');
      return;
    }

    // Transition to ACTIVE immediately if startAt <= now, otherwise SCHEDULED
    auction.state = startMs <= Date.now() ? 'ACTIVE' : 'SCHEDULED';
    auction.revision += 1;

    auditRecords.unshift({
      id: makeUuid(),
      actorId: reqAuth.user.id,
      auctionId: auction.id,
      targetUserId: null,
      action: 'PUBLISHED',
      reason: null,
      createdAt: nowIso()
    });

    broadcastSse('auction.updated', { auctionId: auction.id, revision: auction.revision });
    sendJson(res, 200, toFullAuction(auction, reqAuth.user.id));
    return;
  }

  // --- Cancel Auction: POST /auctions/{id}/cancel ---
  const cancelMatch = pathname.match(/^\/api\/v1\/auctions\/([^/]+)\/cancel$/);
  if (method === 'POST' && cancelMatch) {
    const reqAuth = requireAuth(req, res);
    if (!reqAuth) {
      return;
    }
    if (!requireCsrf(req, res, reqAuth)) {
      return;
    }
    const auction = auctions.find((a) => a.id === cancelMatch[1]);
    if (!auction) {
      sendError(res, 404, 'NOT_FOUND', 'Auction not found.');
      return;
    }
    const isOwner = auction.seller.id === reqAuth.user.id;
    const isAdmin = reqAuth.user.role === 'ADMIN';
    if (!isOwner && !isAdmin) {
      sendError(res, 403, 'FORBIDDEN', 'Only the seller or an administrator may cancel this auction.');
      return;
    }
    if (auction.state !== 'SCHEDULED' && auction.state !== 'ACTIVE') {
      sendError(res, 409, 'INVALID_STATE', 'Only SCHEDULED or ACTIVE auctions can be cancelled.');
      return;
    }

    let body;
    try {
      body = await readJsonBody(req);
    } catch (err) {
      sendError(res, 400, 'VALIDATION_ERROR', 'Invalid JSON body.');
      return;
    }

    const reason = (body.reason || '').trim();
    if (reason.length < 10 || reason.length > 500) {
      sendError(res, 400, 'VALIDATION_ERROR', 'Cancellation reason must be 10-500 characters.');
      return;
    }

    auction.state = 'CANCELLED';
    auction.cancellationReason = reason;
    auction.revision += 1;

    auditRecords.unshift({
      id: makeUuid(),
      actorId: reqAuth.user.id,
      auctionId: auction.id,
      targetUserId: null,
      action: 'CANCELLED',
      reason: reason,
      createdAt: nowIso()
    });

    broadcastSse('auction.updated', { auctionId: auction.id, revision: auction.revision });
    sendJson(res, 200, toFullAuction(auction, reqAuth.user.id));
    return;
  }

  // --- Offer History: GET /auctions/{id}/offers ---
  const offersMatch = pathname.match(/^\/api\/v1\/auctions\/([^/]+)\/offers$/);
  if (offersMatch && method === 'GET') {
    const auction = auctions.find((a) => a.id === offersMatch[1]);
    if (!auction) {
      sendError(res, 404, 'NOT_FOUND', 'Auction not found.');
      return;
    }
    if (auction.type !== 'ASCENDING') {
      sendJson(res, 200, { items: [], nextCursor: null, serverTime: nowIso() });
      return;
    }
    const allOffers = (offersByAuction.get(auction.id) || [])
      .slice()
      .sort((a, b) => b.sequence - a.sequence)
      .map((o) => ({
        id: o.id,
        amountCents: o.amountCents,
        sequence: o.sequence,
        acceptedAt: o.acceptedAt
      }));

    const page = paginateItems(allOffers, query.get('limit'), query.get('cursor'));
    if (page.error) {
      sendError(res, 400, 'INVALID_CURSOR', page.error);
      return;
    }
    sendJson(res, 200, {
      items: page.items,
      nextCursor: page.nextCursor,
      serverTime: nowIso()
    });
    return;
  }

  // --- Submit Bid / Sealed Offer: POST /auctions/{id}/offers ---
  if (offersMatch && method === 'POST') {
    const reqAuth = requireAuth(req, res);
    if (!reqAuth) {
      return;
    }
    if (!requireCsrf(req, res, reqAuth)) {
      return;
    }

    let body;
    try {
      body = await readJsonBody(req);
    } catch (err) {
      sendError(res, 400, 'VALIDATION_ERROR', 'Invalid JSON body.');
      return;
    }

    const idemCheck = checkIdempotency(reqAuth.user.id, method, pathname, req.headers['idempotency-key'], body);
    if (idemCheck.errorStatus) {
      sendError(res, idemCheck.errorStatus, idemCheck.errorCode, idemCheck.errorMessage);
      return;
    }
    if (idemCheck.replay) {
      sendJson(res, idemCheck.replay.statusCode, idemCheck.replay.responseBody);
      return;
    }

    const auction = auctions.find((a) => a.id === offersMatch[1]);
    if (!auction) {
      sendError(res, 404, 'NOT_FOUND', 'Auction not found.');
      return;
    }
    if (auction.seller.id === reqAuth.user.id) {
      sendError(res, 403, 'FORBIDDEN', 'Sellers cannot bid on their own auctions.');
      return;
    }
    if (auction.state !== 'ACTIVE') {
      const errPayload = {
        error: { code: 'AUCTION_NOT_ACTIVE', message: 'Auction is not active.', requestId: makeUuid() },
        serverTime: nowIso()
      };
      saveIdempotencyResult(idemCheck.compositeKey, idemCheck.bodyHash, 409, errPayload);
      sendJson(res, 409, errPayload);
      return;
    }

    const amountCents = body.amountCents;
    if (!Number.isInteger(amountCents) || amountCents < 0) {
      sendError(res, 400, 'VALIDATION_ERROR', 'amountCents must be a non-negative integer.');
      return;
    }

    if (!offersByAuction.has(auction.id)) {
      offersByAuction.set(auction.id, []);
    }
    const existingOffers = offersByAuction.get(auction.id);

    if (auction.type === 'ASCENDING') {
      const minRequired = auction.minimumBidCents || 0;
      if (amountCents < minRequired) {
        const errPayload = {
          error: {
            code: 'BID_TOO_LOW',
            message: 'Bid is below minimum required bid.',
            details: { minimumBidCents: minRequired },
            requestId: makeUuid()
          },
          serverTime: nowIso()
        };
        saveIdempotencyResult(idemCheck.compositeKey, idemCheck.bodyHash, 409, errPayload);
        sendJson(res, 409, errPayload);
        return;
      }

      const previousLead = existingOffers[existingOffers.length - 1];
      const offer = {
        id: makeUuid(),
        auctionId: auction.id,
        bidderId: reqAuth.user.id,
        kind: 'BID',
        amountCents: amountCents,
        sequence: existingOffers.length + 1,
        acceptedAt: nowIso()
      };
      existingOffers.push(offer);

      const increment = (auction.pricing && auction.pricing.incrementCents) || 100;
      auction.currentPriceCents = amountCents;
      auction.minimumBidCents = amountCents + increment;
      auction.revision += 1;

      if (previousLead && previousLead.bidderId !== reqAuth.user.id) {
        pushNotification(
          previousLead.bidderId,
          'OUTBID',
          auction.id,
          'You Were Outbid',
          'A higher bid was placed on ' + auction.title + '.'
        );
      }

      const responsePayload = {
        offer: {
          id: offer.id,
          auctionId: offer.auctionId,
          kind: offer.kind,
          amountCents: offer.amountCents,
          sequence: offer.sequence,
          acceptedAt: offer.acceptedAt
        },
        revision: auction.revision,
        serverTime: nowIso()
      };
      saveIdempotencyResult(idemCheck.compositeKey, idemCheck.bodyHash, 201, responsePayload);
      broadcastSse('auction.updated', { auctionId: auction.id, revision: auction.revision });
      sendJson(res, 201, responsePayload);
      return;
    }

    if (auction.type === 'SEALED') {
      const alreadySubmitted = existingOffers.some((o) => o.bidderId === reqAuth.user.id);
      if (alreadySubmitted) {
        const errPayload = {
          error: { code: 'OFFER_EXISTS', message: 'You have already submitted a sealed offer for this auction.', requestId: makeUuid() },
          serverTime: nowIso()
        };
        saveIdempotencyResult(idemCheck.compositeKey, idemCheck.bodyHash, 409, errPayload);
        sendJson(res, 409, errPayload);
        return;
      }

      const minOffer = (auction.pricing && auction.pricing.minimumOfferCents) || 0;
      if (amountCents < minOffer) {
        const errPayload = {
          error: {
            code: 'BID_TOO_LOW',
            message: 'Offer is below minimum offer amount.',
            details: { minimumBidCents: minOffer },
            requestId: makeUuid()
          },
          serverTime: nowIso()
        };
        saveIdempotencyResult(idemCheck.compositeKey, idemCheck.bodyHash, 409, errPayload);
        sendJson(res, 409, errPayload);
        return;
      }

      const offer = {
        id: makeUuid(),
        auctionId: auction.id,
        bidderId: reqAuth.user.id,
        kind: 'SEALED_OFFER',
        amountCents: amountCents,
        sequence: existingOffers.length + 1,
        acceptedAt: nowIso()
      };
      existingOffers.push(offer);
      auction.revision += 1;

      const responsePayload = {
        offer: {
          id: offer.id,
          auctionId: offer.auctionId,
          kind: offer.kind,
          amountCents: offer.amountCents,
          sequence: offer.sequence,
          acceptedAt: offer.acceptedAt
        },
        revision: auction.revision,
        serverTime: nowIso()
      };
      saveIdempotencyResult(idemCheck.compositeKey, idemCheck.bodyHash, 201, responsePayload);
      broadcastSse('auction.updated', { auctionId: auction.id, revision: auction.revision });
      sendJson(res, 201, responsePayload);
      return;
    }

    sendError(res, 409, 'INVALID_STATE', 'Use /purchase for DESCENDING auctions.');
    return;
  }

  // --- Descending Purchase: POST /auctions/{id}/purchase ---
  const purchaseMatch = pathname.match(/^\/api\/v1\/auctions\/([^/]+)\/purchase$/);
  if (method === 'POST' && purchaseMatch) {
    const reqAuth = requireAuth(req, res);
    if (!reqAuth) {
      return;
    }
    if (!requireCsrf(req, res, reqAuth)) {
      return;
    }

    let body;
    try {
      body = await readJsonBody(req);
    } catch (err) {
      sendError(res, 400, 'VALIDATION_ERROR', 'Invalid JSON body.');
      return;
    }

    const idemCheck = checkIdempotency(reqAuth.user.id, method, pathname, req.headers['idempotency-key'], body);
    if (idemCheck.errorStatus) {
      sendError(res, idemCheck.errorStatus, idemCheck.errorCode, idemCheck.errorMessage);
      return;
    }
    if (idemCheck.replay) {
      sendJson(res, idemCheck.replay.statusCode, idemCheck.replay.responseBody);
      return;
    }

    const auction = auctions.find((a) => a.id === purchaseMatch[1]);
    if (!auction) {
      sendError(res, 404, 'NOT_FOUND', 'Auction not found.');
      return;
    }
    if (auction.seller.id === reqAuth.user.id) {
      sendError(res, 403, 'FORBIDDEN', 'Sellers cannot purchase their own auctions.');
      return;
    }
    if (auction.type !== 'DESCENDING' || auction.state !== 'ACTIVE') {
      sendError(res, 409, 'AUCTION_NOT_ACTIVE', 'Auction is not available for purchase.');
      return;
    }
    if (body.expectedPriceCents !== auction.currentPriceCents) {
      const errPayload = {
        error: {
          code: 'PRICE_CHANGED',
          message: 'Current price differs from expectedPriceCents.',
          details: { currentPriceCents: auction.currentPriceCents },
          requestId: makeUuid()
        },
        serverTime: nowIso()
      };
      saveIdempotencyResult(idemCheck.compositeKey, idemCheck.bodyHash, 409, errPayload);
      sendJson(res, 409, errPayload);
      return;
    }

    if (!offersByAuction.has(auction.id)) {
      offersByAuction.set(auction.id, []);
    }
    const existingOffers = offersByAuction.get(auction.id);
    const settledAt = nowIso();

    const offer = {
      id: makeUuid(),
      auctionId: auction.id,
      bidderId: reqAuth.user.id,
      kind: 'BID',
      amountCents: auction.currentPriceCents,
      sequence: existingOffers.length + 1,
      acceptedAt: settledAt
    };
    existingOffers.push(offer);

    auction.state = 'ENDED';
    auction.revision += 1;
    auction.result = {
      outcome: 'SOLD',
      winningAmountCents: auction.currentPriceCents,
      settledAt: settledAt
    };

    pushNotification(
      reqAuth.user.id,
      'AUCTION_WON',
      auction.id,
      'Purchase Confirmed',
      'You won ' + auction.title + '!'
    );
    pushNotification(
      auction.seller.id,
      'AUCTION_SOLD',
      auction.id,
      'Item Sold',
      'Your item ' + auction.title + ' was purchased!'
    );

    const responsePayload = {
      offer: {
        id: offer.id,
        auctionId: offer.auctionId,
        kind: offer.kind,
        amountCents: offer.amountCents,
        sequence: offer.sequence,
        acceptedAt: offer.acceptedAt
      },
      revision: auction.revision,
      result: auction.result,
      serverTime: settledAt
    };
    saveIdempotencyResult(idemCheck.compositeKey, idemCheck.bodyHash, 201, responsePayload);
    broadcastSse('auction.updated', { auctionId: auction.id, revision: auction.revision });
    sendJson(res, 201, responsePayload);
    return;
  }

  // --- My Offer: GET /auctions/{id}/my-offer ---
  const myOfferMatch = pathname.match(/^\/api\/v1\/auctions\/([^/]+)\/my-offer$/);
  if (method === 'GET' && myOfferMatch) {
    const reqAuth = requireAuth(req, res);
    if (!reqAuth) {
      return;
    }
    const auction = auctions.find((a) => a.id === myOfferMatch[1]);
    if (!auction) {
      sendError(res, 404, 'NOT_FOUND', 'Auction not found.');
      return;
    }
    const userOffers = (offersByAuction.get(auction.id) || []).filter((o) => o.bidderId === reqAuth.user.id);
    const latest = userOffers.length > 0 ? userOffers[userOffers.length - 1] : null;
    sendJson(res, 200, {
      offer: latest
        ? {
            id: latest.id,
            auctionId: latest.auctionId,
            kind: latest.kind,
            amountCents: latest.amountCents,
            sequence: latest.sequence,
            acceptedAt: latest.acceptedAt
          }
        : null,
      serverTime: nowIso()
    });
    return;
  }

  // --- Auction Result: GET /auctions/{id}/result ---
  const resultMatch = pathname.match(/^\/api\/v1\/auctions\/([^/]+)\/result$/);
  if (method === 'GET' && resultMatch) {
    const auction = auctions.find((a) => a.id === resultMatch[1]);
    if (!auction) {
      sendError(res, 404, 'NOT_FOUND', 'Auction not found.');
      return;
    }
    sendJson(res, 200, {
      result: auction.result || null,
      serverTime: nowIso()
    });
    return;
  }

  // --- Counterpart Contact: GET /auctions/{id}/contact ---
  const contactMatch = pathname.match(/^\/api\/v1\/auctions\/([^/]+)\/contact$/);
  if (method === 'GET' && contactMatch) {
    const reqAuth = requireAuth(req, res);
    if (!reqAuth) {
      return;
    }
    const auction = auctions.find((a) => a.id === contactMatch[1]);
    if (!auction) {
      sendError(res, 404, 'NOT_FOUND', 'Auction not found.');
      return;
    }
    if (auction.state !== 'ENDED' || !auction.result || auction.result.outcome !== 'SOLD') {
      sendError(res, 409, 'INVALID_STATE', 'Contact details are available only after a SOLD outcome.');
      return;
    }
    const offers = offersByAuction.get(auction.id) || [];
    const winningOffer = offers[offers.length - 1];
    const winnerUser = winningOffer ? users.find((u) => u.id === winningOffer.bidderId) : null;
    const sellerUser = users.find((u) => u.id === auction.seller.id);

    if (reqAuth.user.id === auction.seller.id && winnerUser) {
      sendJson(res, 200, {
        displayName: winnerUser.displayName,
        email: winnerUser.email,
        serverTime: nowIso()
      });
      return;
    }
    if (winnerUser && reqAuth.user.id === winnerUser.id && sellerUser) {
      sendJson(res, 200, {
        displayName: sellerUser.displayName,
        email: sellerUser.email,
        serverTime: nowIso()
      });
      return;
    }

    sendError(res, 403, 'FORBIDDEN', 'Only the seller and winning bidder may view contact details.');
    return;
  }

  // --- Watchlist: PUT/DELETE /auctions/{id}/watch ---
  const watchMatch = pathname.match(/^\/api\/v1\/auctions\/([^/]+)\/watch$/);
  if (watchMatch && (method === 'PUT' || method === 'DELETE')) {
    const reqAuth = requireAuth(req, res);
    if (!reqAuth) {
      return;
    }
    if (!requireCsrf(req, res, reqAuth)) {
      return;
    }
    const auction = auctions.find((a) => a.id === watchMatch[1]);
    if (!auction) {
      sendError(res, 404, 'NOT_FOUND', 'Auction not found.');
      return;
    }

    if (!watchlistByUser.has(reqAuth.user.id)) {
      watchlistByUser.set(reqAuth.user.id, new Set());
    }
    const userWatch = watchlistByUser.get(reqAuth.user.id);

    if (method === 'PUT') {
      if (auction.state !== 'SCHEDULED' && auction.state !== 'ACTIVE') {
        sendError(res, 409, 'INVALID_STATE', 'Only SCHEDULED or ACTIVE auctions can be watched.');
        return;
      }
      userWatch.add(auction.id);
      sendEmpty(res, 204);
      return;
    }

    if (method === 'DELETE') {
      userWatch.delete(auction.id);
      sendEmpty(res, 204);
      return;
    }
  }

  // --- Notifications ---
  if (method === 'GET' && pathname === '/api/v1/notifications') {
    const reqAuth = requireAuth(req, res);
    if (!reqAuth) {
      return;
    }
    let list = notificationsByUser.get(reqAuth.user.id) || [];
    if (query.get('unreadOnly') === 'true') {
      list = list.filter((n) => n.readAt === null);
    }
    const page = paginateItems(list, query.get('limit'), query.get('cursor'));
    if (page.error) {
      sendError(res, 400, 'INVALID_CURSOR', page.error);
      return;
    }
    sendJson(res, 200, {
      items: page.items,
      nextCursor: page.nextCursor,
      serverTime: nowIso()
    });
    return;
  }

  if (method === 'GET' && pathname === '/api/v1/notifications/unread-count') {
    const reqAuth = requireAuth(req, res);
    if (!reqAuth) {
      return;
    }
    const list = notificationsByUser.get(reqAuth.user.id) || [];
    const count = list.filter((n) => n.readAt === null).length;
    sendJson(res, 200, { count: count, serverTime: nowIso() });
    return;
  }

  const notifReadMatch = pathname.match(/^\/api\/v1\/notifications\/([^/]+)\/read$/);
  if (method === 'PUT' && notifReadMatch) {
    const reqAuth = requireAuth(req, res);
    if (!reqAuth) {
      return;
    }
    if (!requireCsrf(req, res, reqAuth)) {
      return;
    }
    const list = notificationsByUser.get(reqAuth.user.id) || [];
    const notif = list.find((n) => n.id === notifReadMatch[1]);
    if (!notif) {
      sendError(res, 404, 'NOT_FOUND', 'Notification not found.');
      return;
    }
    if (!notif.readAt) {
      notif.readAt = nowIso();
    }
    sendJson(res, 200, notif);
    return;
  }

  // --- Push ---
  if (method === 'GET' && pathname === '/api/v1/push/public-key') {
    const reqAuth = requireAuth(req, res);
    if (!reqAuth) {
      return;
    }
    sendJson(res, 200, {
      publicKey: 'BEl62iUYgUivxIkv69yViEuiBIa-Ib9-SkvMeAtA3LFgDzkrxZJjSgSnfckjBJuBkr3qBUYIHBQFLXYp5Nksh8U',
      serverTime: nowIso()
    });
    return;
  }

  if (pathname === '/api/v1/push/subscriptions') {
    const reqAuth = requireAuth(req, res);
    if (!reqAuth) {
      return;
    }
    if (!pushSubscriptionsByUser.has(reqAuth.user.id)) {
      pushSubscriptionsByUser.set(reqAuth.user.id, []);
    }
    const userSubs = pushSubscriptionsByUser.get(reqAuth.user.id);

    if (method === 'GET') {
      const page = paginateItems(userSubs, query.get('limit'), query.get('cursor'));
      if (page.error) {
        sendError(res, 400, 'INVALID_CURSOR', page.error);
        return;
      }
      sendJson(res, 200, {
        items: page.items,
        nextCursor: page.nextCursor,
        serverTime: nowIso()
      });
      return;
    }

    if (method === 'POST') {
      if (!requireCsrf(req, res, reqAuth)) {
        return;
      }
      let body;
      try {
        body = await readJsonBody(req);
      } catch (err) {
        sendError(res, 400, 'VALIDATION_ERROR', 'Invalid JSON body.');
        return;
      }
      if (!body.endpoint || !body.endpoint.startsWith('https://') || !body.keys || !body.deviceLabel) {
        sendError(res, 400, 'VALIDATION_ERROR', 'Valid HTTPS endpoint, keys, and deviceLabel are required.');
        return;
      }
      const existing = userSubs.find((s) => s.endpoint === body.endpoint);
      if (existing) {
        existing.deviceLabel = body.deviceLabel;
        existing.disabledAt = null;
        sendJson(res, 200, {
          id: existing.id,
          deviceLabel: existing.deviceLabel,
          createdAt: existing.createdAt,
          serverTime: nowIso()
        });
        return;
      }
      const created = {
        id: makeUuid(),
        endpoint: body.endpoint,
        deviceLabel: body.deviceLabel,
        createdAt: nowIso(),
        disabledAt: null
      };
      userSubs.push(created);
      sendJson(res, 201, {
        id: created.id,
        deviceLabel: created.deviceLabel,
        createdAt: created.createdAt,
        serverTime: nowIso()
      });
      return;
    }
  }

  const pushDeleteMatch = pathname.match(/^\/api\/v1\/push\/subscriptions\/([^/]+)$/);
  if (method === 'DELETE' && pushDeleteMatch) {
    const reqAuth = requireAuth(req, res);
    if (!reqAuth) {
      return;
    }
    if (!requireCsrf(req, res, reqAuth)) {
      return;
    }
    const userSubs = pushSubscriptionsByUser.get(reqAuth.user.id) || [];
    const idx = userSubs.findIndex((s) => s.id === pushDeleteMatch[1]);
    if (idx >= 0) {
      userSubs.splice(idx, 1);
    }
    sendEmpty(res, 204);
    return;
  }

  // --- SSE Events: GET /api/v1/events ---
  if (method === 'GET' && pathname === '/api/v1/events') {
    const reqAuth = requireAuth(req, res);
    if (!reqAuth) {
      return;
    }
    res.writeHead(200, {
      'Content-Type': 'text/event-stream',
      'Cache-Control': 'no-cache',
      'Connection': 'keep-alive'
    });
    res.write(': connected\n\n');
    const client = { userId: reqAuth.user.id, res: res };
    sseClients.add(client);

    const keepAlive = setInterval(() => {
      try {
        res.write(': ping\n\n');
      } catch (err) {
        clearInterval(keepAlive);
        sseClients.delete(client);
      }
    }, 20000);

    req.on('close', () => {
      clearInterval(keepAlive);
      sseClients.delete(client);
    });
    return;
  }

  // --- Admin: Users ---
  if (method === 'GET' && pathname === '/api/v1/admin/users') {
    const adminCtx = requireAdmin(req, res);
    if (!adminCtx) {
      return;
    }
    const q = (query.get('q') || '').trim().toLowerCase();
    const blockedParam = query.get('blocked');

    const filtered = users.filter((u) => {
      if (q && !u.email.toLowerCase().includes(q) && !u.displayName.toLowerCase().includes(q)) {
        return false;
      }
      if (blockedParam === 'true' && !u.blockedAt) {
        return false;
      }
      if (blockedParam === 'false' && u.blockedAt) {
        return false;
      }
      return true;
    }).map((u) => ({
      id: u.id,
      email: u.email,
      displayName: u.displayName,
      role: u.role,
      blockedAt: u.blockedAt,
      createdAt: u.createdAt
    }));

    const page = paginateItems(filtered, query.get('limit'), query.get('cursor'));
    if (page.error) {
      sendError(res, 400, 'INVALID_CURSOR', page.error);
      return;
    }
    sendJson(res, 200, {
      items: page.items,
      nextCursor: page.nextCursor,
      serverTime: nowIso()
    });
    return;
  }

  const blockMatch = pathname.match(/^\/api\/v1\/admin\/users\/([^/]+)\/block$/);
  if (blockMatch && (method === 'PUT' || method === 'DELETE')) {
    const adminCtx = requireAdmin(req, res);
    if (!adminCtx) {
      return;
    }
    if (!requireCsrf(req, res, adminCtx)) {
      return;
    }
    const target = users.find((u) => u.id === blockMatch[1]);
    if (!target) {
      sendError(res, 404, 'NOT_FOUND', 'User not found.');
      return;
    }
    if (target.id === adminCtx.user.id || target.role === 'ADMIN') {
      sendError(res, 403, 'FORBIDDEN', 'Cannot block yourself or another administrator.');
      return;
    }

    if (method === 'PUT') {
      let body;
      try {
        body = await readJsonBody(req);
      } catch (err) {
        sendError(res, 400, 'VALIDATION_ERROR', 'Invalid JSON body.');
        return;
      }
      const reason = (body.reason || '').trim();
      if (reason.length < 10 || reason.length > 500) {
        sendError(res, 400, 'VALIDATION_ERROR', 'Block reason must be 10-500 characters.');
        return;
      }
      if (!target.blockedAt) {
        target.blockedAt = nowIso();
        // Revoke active sessions & SSE streams for blocked user
        for (const [tok, sess] of sessions.entries()) {
          if (sess.userId === target.id) {
            sessions.delete(tok);
          }
        }
        for (const client of sseClients) {
          if (client.userId === target.id) {
            client.res.end();
            sseClients.delete(client);
          }
        }
        auditRecords.unshift({
          id: makeUuid(),
          actorId: adminCtx.user.id,
          auctionId: null,
          targetUserId: target.id,
          action: 'USER_BLOCKED',
          reason: reason,
          createdAt: nowIso()
        });
      }
    } else if (method === 'DELETE') {
      if (target.blockedAt) {
        target.blockedAt = null;
        auditRecords.unshift({
          id: makeUuid(),
          actorId: adminCtx.user.id,
          auctionId: null,
          targetUserId: target.id,
          action: 'USER_UNBLOCKED',
          reason: null,
          createdAt: nowIso()
        });
      }
    }

    sendJson(res, 200, {
      id: target.id,
      email: target.email,
      displayName: target.displayName,
      role: target.role,
      blockedAt: target.blockedAt,
      createdAt: target.createdAt
    });
    return;
  }

  // --- Admin: Audit ---
  if (method === 'GET' && pathname === '/api/v1/admin/audit') {
    const adminCtx = requireAdmin(req, res);
    if (!adminCtx) {
      return;
    }
    const auctionIdFilter = query.get('auctionId') || '';
    const userIdFilter = query.get('userId') || '';

    const filtered = auditRecords.filter((rec) => {
      if (auctionIdFilter && rec.auctionId !== auctionIdFilter) {
        return false;
      }
      if (userIdFilter && rec.actorId !== userIdFilter && rec.targetUserId !== userIdFilter) {
        return false;
      }
      return true;
    });

    const page = paginateItems(filtered, query.get('limit'), query.get('cursor'));
    if (page.error) {
      sendError(res, 400, 'INVALID_CURSOR', page.error);
      return;
    }
    sendJson(res, 200, {
      items: page.items,
      nextCursor: page.nextCursor,
      serverTime: nowIso()
    });
    return;
  }

  sendError(res, 404, 'NOT_FOUND', 'API endpoint not found: ' + method + ' ' + pathname);
}

function serveStaticFile(req, res, pathname) {
  let relativePath = pathname === '/' ? 'index.html' : pathname.replace(/^\/+/, '');
  const safePath = path.normalize(relativePath).replace(/^(\.\.(\/|\|$))+/, '');
  const fullPath = path.join(ROOT_DIR, safePath);

  if (!fullPath.startsWith(ROOT_DIR)) {
    res.writeHead(403, { 'Content-Type': 'text/plain' });
    res.end('Forbidden');
    return;
  }

  fs.readFile(fullPath, (err, data) => {
    if (err) {
      res.writeHead(404, { 'Content-Type': 'text/plain' });
      res.end('Not found');
      return;
    }
    const ext = path.extname(fullPath).toLowerCase();
    const contentType = MIME_TYPES[ext] || 'application/octet-stream';
    res.writeHead(200, { 'Content-Type': contentType });
    res.end(data);
  });
}

const server = http.createServer(async (req, res) => {
  const urlObj = new URL(req.url, 'http://' + (req.headers.host || 'localhost:' + PORT));
  if (urlObj.pathname.startsWith('/api/v1')) {
    await handleApi(req, res, urlObj);
    return;
  }
  serveStaticFile(req, res, urlObj.pathname);
});

server.keepAliveTimeout = 65000;
server.headersTimeout = 66000;

server.listen(PORT, () => {
  console.log('AuctionHub server running at http://localhost:' + PORT);
  console.log('Demo accounts (password: password1234):');
  console.log('  Admin:  admin@auctionhub.local');
  console.log('  Seller: alice@auctionhub.local');
  console.log('  Bidder: bob@auctionhub.local');
});
