import { apiRequest, generateUUID } from '../../core/api.js';
import { attempt, withBusy } from '../../lib/dom.js';
import { formatEur, parseEurosStringToCents } from '../../lib/money.js';
import { auctionState } from './state.js';
import { showAuctionBanner } from './render.js';

const ACTION_BUTTON_IDS = ['place-bid-btn', 'buy-now-btn', 'sealed-btn', 'watch-btn', 'cancel-btn'];

// Reuse one Idempotency-Key per identical request so a retry after a network
// failure can't create a duplicate offer.
let pendingKey = null;

function getIdempotencyKey(path, body) {
  const fingerprint = path + JSON.stringify(body);
  if (!pendingKey || pendingKey.fingerprint !== fingerprint) {
    pendingKey = { fingerprint, key: generateUUID() };
  }
  return pendingKey.key;
}

function clearIdempotencyKey() {
  pendingKey = null;
}

function auctionPath(suffix) {
  return `/auctions/${encodeURIComponent(auctionState.id)}${suffix}`;
}

function runAuctionAction(fn) {
  return withBusy(ACTION_BUTTON_IDS, () => attempt(fn, showAuctionBanner, 'Something went wrong.'));
}

export async function submitOfferAction(inputId, successMessage, confirmMessage, onReload) {
  const rawVal = document.getElementById(inputId).value;
  const cents = parseEurosStringToCents(rawVal);
  if (cents === null || cents <= 0) {
    showAuctionBanner('Enter a valid amount in EUR.', true);
    return;
  }

  if (confirmMessage && !confirm(confirmMessage(cents))) {
    return;
  }

  const path = auctionPath('/offers');
  const payload = { amountCents: cents };
  const key = getIdempotencyKey(path, payload);

  await runAuctionAction(async () => {
    await apiRequest(path, {
      method: 'POST',
      headers: { 'Idempotency-Key': key },
      body: payload
    });
    clearIdempotencyKey();
    showAuctionBanner(successMessage);
    await onReload();
  });
}

const getLatestPriceCents = () => auctionState.auction?.currentPriceCents;

async function attemptDescendingPurchase(priceCents, allowRetryOnChange, onReload) {
  const path = auctionPath('/purchase');
  const payload = { expectedPriceCents: priceCents };
  const key = getIdempotencyKey(path, payload);

  try {
    await apiRequest(path, {
      method: 'POST',
      headers: { 'Idempotency-Key': key },
      body: payload
    });
    clearIdempotencyKey();
    showAuctionBanner('Purchase successful! You won the auction.');
    await onReload();
  } catch (err) {
    await onReload();
    if (allowRetryOnChange && err?.code === 'PRICE_CHANGED') {
      const updatedCents = err?.details?.currentPriceCents ?? getLatestPriceCents();
      if (typeof updatedCents === 'number') {
        const confirmed = confirm(`Price changed to ${formatEur(updatedCents)}. Confirm purchase at this new price?`);
        if (confirmed) {
          await attemptDescendingPurchase(updatedCents, false, onReload);
          return;
        }
      }
    }
    throw err;
  }
}

export async function submitDescendingPurchaseAction(onReload) {
  const displayedPrice = getLatestPriceCents();
  if (!confirm(`Confirm purchase at ${formatEur(displayedPrice)}?`)) {
    return;
  }

  await runAuctionAction(() => attemptDescendingPurchase(displayedPrice, true, onReload));
}

export async function toggleWatchAction(onReload) {
  const method = auctionState.auction?.isWatching ? 'DELETE' : 'PUT';
  await runAuctionAction(async () => {
    await apiRequest(auctionPath('/watch'), { method });
    await onReload();
  });
}

export async function cancelAuctionAction(onReload) {
  const reason = prompt('Enter cancellation reason (10-500 characters):');
  if (!reason) {
    return;
  }

  await runAuctionAction(async () => {
    await apiRequest(auctionPath('/cancel'), {
      method: 'POST',
      body: { reason }
    });
    await onReload();
  });
}
