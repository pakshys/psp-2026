import { apiRequest } from '../core/api.js';
import { bootPage } from '../core/page.js';
import { connectRealtime } from '../core/sse.js';
import { getCurrentUser } from '../core/session.js';
import { formatEur } from '../lib/money.js';
import {
  scheduleNextChangeRefresh,
  scheduleStartRefresh,
  startCountdownTicker,
  startFinalizingPoll,
  stopAllAuctionTimers,
  stopFinalizingPoll,
  stopNextChangeTimer,
  stopScheduledStartTimer,
  syncClockOffset
} from './auction/timers.js';

const auctionId = new URLSearchParams(window.location.search).get('id');
let auction = null;
let galleryImages = [];
let currentImageIndex = 0;
let loadSeq = 0;
let pendingKey = null;

function showBanner(message, isError = false) {
  showNotice('status-banner', message, isError);
}

function setActionButtonsDisabled(disabled) {
  for (const id of ['place-bid-btn', 'buy-now-btn', 'sealed-btn', 'watch-btn', 'cancel-btn']) {
    const btn = document.getElementById(id);
    if (btn) {
      btn.disabled = disabled;
    }
  }
}

async function runAction(fn) {
  setActionButtonsDisabled(true);
  try {
    await fn();
  } catch (err) {
    showBanner(err?.message || 'Something went wrong.', true);
  } finally {
    setActionButtonsDisabled(false);
  }
}

function isCurrentUserSeller() {
  if (!currentUser || !auction) {
    return false;
  }
  return currentUser.id === auction.seller.id;
}

function isCurrentUserAdmin() {
  return String(currentUser?.role || '').toUpperCase() === 'ADMIN' || Boolean(currentUser?.isAdmin);
}

function canCancelAuction() {
  if (!currentUser || !auction) {
    return false;
  }

  const isSeller = isCurrentUserSeller();
  const isAdmin = isCurrentUserAdmin();

  if (isSeller) {
    return auction.state === 'SCHEDULED';
  }

  if (isAdmin) {
    return auction.state === 'SCHEDULED' || auction.state === 'ACTIVE';
  }

  return false;
}

function updateGalleryDisplay() {
  const galleryEl = document.getElementById('auc-gallery');
  const imgEl = document.getElementById('auc-gallery-img');
  const counterEl = document.getElementById('auc-img-counter');
  const prevBtn = document.getElementById('prev-img-btn');
  const nextBtn = document.getElementById('next-img-btn');

  if (!galleryEl || !imgEl) {
    return;
  }

  if (galleryImages.length === 0) {
    galleryEl.classList.add('hidden');
    imgEl.removeAttribute('src');
    return;
  }

  currentImageIndex = Math.max(0, Math.min(currentImageIndex, galleryImages.length - 1));
  const activeImage = galleryImages[currentImageIndex];

  galleryEl.classList.remove('hidden');
  imgEl.src = activeImage.url;
  imgEl.alt = auction?.title || 'Auction image';

  if (counterEl) {
    counterEl.textContent = `Image ${currentImageIndex + 1} of ${galleryImages.length}`;
  }

  const hasMultiple = galleryImages.length > 1;
  if (prevBtn) {
    prevBtn.disabled = !hasMultiple;
  }
  if (nextBtn) {
    nextBtn.disabled = !hasMultiple;
  }
}

function showPreviousImage() {
  if (galleryImages.length <= 1) {
    return;
  }
  currentImageIndex = (currentImageIndex - 1 + galleryImages.length) % galleryImages.length;
  updateGalleryDisplay();
}

function showNextImage() {
  if (galleryImages.length <= 1) {
    return;
  }
  currentImageIndex = (currentImageIndex + 1) % galleryImages.length;
  updateGalleryDisplay();
}

function renderAuctionImages() {
  galleryImages = getImageItems(auction?.images);
  if (currentImageIndex >= galleryImages.length) {
    currentImageIndex = 0;
  }
  updateGalleryDisplay();
}

function renderCountdown() {
  const countdownEl = document.getElementById('auc-countdown');
  if (!countdownEl || !auction) {
    return;
  }

  const nowAdjusted = Date.now() + clockOffsetMs;

  if (auction.state === 'SCHEDULED') {
    countdownEl.textContent = 'Starts in: ' + formatCountdown(auction.startAt, nowAdjusted);
    return;
  }

  if (auction.state === 'ACTIVE') {
    countdownEl.textContent = 'Ends in: ' + formatCountdown(auction.endAt, nowAdjusted);
    return;
  }

  countdownEl.textContent = '';
}

function scheduleStartRefresh() {
  stopScheduledStartTimer();

  if (!auction || auction.state !== 'SCHEDULED' || !auction.startAt) {
    return;
  }

  const startServerMs = new Date(auction.startAt).getTime();
  if (Number.isNaN(startServerMs)) {
    return;
  }

  const startLocalMs = startServerMs - clockOffsetMs + 250;
  const delayMs = Math.max(250, startLocalMs - Date.now());

  scheduledStartTimer = setTimeout(async () => {
    try {
      await loadAuctionDetail();
    } catch (err) {

    }
  }, delayMs);
}

function getNextDescendingChangeMs() {
  if (auction?.nextPriceChangeAt) {
    const parsed = new Date(auction.nextPriceChangeAt).getTime();
    if (!Number.isNaN(parsed)) {
      return parsed;
    }
  }

  const stepSeconds = Number(auction?.pricing?.stepSeconds);
  const startMs = auction?.startAt ? new Date(auction.startAt).getTime() : NaN;
  const floorCents = auction?.pricing?.floorPriceCents;
  const currentCents = auction?.currentPriceCents;

  if (
    Number.isFinite(stepSeconds) &&
    stepSeconds > 0 &&
    !Number.isNaN(startMs) &&
    typeof currentCents === 'number' &&
    typeof floorCents === 'number' &&
    currentCents > floorCents
  ) {
    const serverNowMs = Date.now() + clockOffsetMs;
    const elapsedSec = Math.max(0, Math.floor((serverNowMs - startMs) / 1000));
    const nextStepIndex = Math.floor(elapsedSec / stepSeconds) + 1;
    return startMs + nextStepIndex * stepSeconds * 1000;
  }

  return null;
}

function renderBasicInfo() {
  document.getElementById('auc-type').textContent = auction.type;
  const stateEl = document.getElementById('auc-state');
  stateEl.textContent = auction.state;
  stateEl.className = 'tag tag-' + String(auction.state || '').toLowerCase();
  document.getElementById('auc-title').textContent = auction.title;
  document.getElementById('auc-seller').textContent = auction.seller?.displayName || '';
  document.getElementById('auc-category').textContent = auction.category;
  document.getElementById('auc-description').textContent = auction.description;
  document.getElementById('auc-start').textContent = formatTime(auction.startAt);
  document.getElementById('auc-end').textContent = formatTime(auction.endAt);
  renderAuctionImages();
  renderCountdown();
}

function renderSellerAndWatchControls() {
  const isSeller = isCurrentUserSeller();
  const watchBtn = document.getElementById('watch-btn');
  const cancelBtn = document.getElementById('cancel-btn');

  const canWatch = currentUser && !isSeller && (auction.state === 'SCHEDULED' || auction.state === 'ACTIVE');
  if (canWatch) {
    watchBtn.classList.remove('hidden');
    watchBtn.textContent = auction.isWatching ? 'Unwatch' : 'Watch Auction';
  } else {
    watchBtn.classList.add('hidden');
  }

  cancelBtn.classList.toggle('hidden', !canCancelAuction());
}

function renderPriceAndForms() {
  const priceEl = document.getElementById('price-info');

  if (auction.type === 'ASCENDING') {
    priceEl.textContent = `Current: ${formatEur(auction.currentPriceCents)} (Min next bid: ${formatEur(auction.minimumBidCents)})`;
  } else if (auction.type === 'DESCENDING') {
    if (auction.state === 'ACTIVE') {
      priceEl.textContent = `Current Price: ${formatEur(auction.currentPriceCents)}`;
    } else {
      priceEl.textContent = `Start: ${formatEur(auction.pricing?.startingPriceCents)} | Floor: ${formatEur(auction.pricing?.floorPriceCents)}`;
    }
  } else {
    priceEl.textContent = `Minimum Sealed Offer: ${formatEur(auction.pricing?.minimumOfferCents)}`;
  }

  const canParticipate = currentUser && !isCurrentUserSeller() && auction.state === 'ACTIVE';
  document.getElementById('ascending-box').classList.toggle('hidden', !(canParticipate && auction.type === 'ASCENDING'));
  document.getElementById('descending-box').classList.toggle('hidden', !(canParticipate && auction.type === 'DESCENDING'));
  document.getElementById('sealed-box').classList.toggle('hidden', !(canParticipate && auction.type === 'SEALED'));
}

async function loadMyOffer() {
  if (!currentUser || isCurrentUserSeller()) {
    return;
  }
  if (auction.type !== 'ASCENDING' && auction.type !== 'SEALED') {
    return;
  }

  const myOffer = await apiRequest(`/auctions/${encodeURIComponent(auctionId)}/my-offer`);
  const infoEl = document.getElementById('my-offer-info');

  if (myOffer?.offer) {
    infoEl.textContent = 'Your submitted offer: ' + formatEur(myOffer.offer.amountCents);
  } else if (auction.type === 'SEALED') {
    infoEl.textContent = 'No offer submitted';
  } else {
    infoEl.textContent = 'You have not submitted an offer.';
  }
}

async function loadBidHistory() {
  if (auction.type !== 'ASCENDING') {
    return;
  }
  document.getElementById('history-box').classList.remove('hidden');
  const historyData = await apiRequest(`/auctions/${encodeURIComponent(auctionId)}/offers`);

  document.getElementById('history-body').innerHTML = (historyData.items || [])
    .map((offer) => `<tr><td>#${escapeHtml(offer.sequence)}</td><td>${escapeHtml(formatEur(offer.amountCents))}</td><td>${escapeHtml(formatTime(offer.acceptedAt))}</td></tr>`)
    .join('');
}

async function loadResultAndContact() {
  const resultBox = document.getElementById('result-box');
  const summaryEl = document.getElementById('result-summary');

  if (auction.state === 'FINALIZING') {
    startFinalizingPoll();
    resultBox.classList.remove('hidden');
    summaryEl.textContent = 'Result pending';
    return;
  }

  stopFinalizingPoll();

  if (auction.state === 'CANCELLED' || auction.state === 'ENDED') {
    stopScheduledStartTimer();
    stopNextChangeTimer();
  }

  if (auction.state === 'CANCELLED') {
    resultBox.classList.remove('hidden');
    summaryEl.textContent = 'CANCELLED: ' + (auction.cancellationReason || '');
    return;
  }

  if (auction.state !== 'ENDED') {
    return;
  }

  let resultData = auction.result;
  if (!resultData) {
    try {
      const res = await apiRequest(`/auctions/${encodeURIComponent(auctionId)}/result`);
      resultData = res?.result || null;
    } catch (err) {
      resultData = null;
    }
  }

  if (!resultData) {
    resultBox.classList.remove('hidden');
    summaryEl.textContent = 'Result pending';
    return;
  }

  resultBox.classList.remove('hidden');
  if (resultData.outcome === 'SOLD') {
    summaryEl.textContent = `SOLD for ${formatEur(resultData.winningAmountCents)} at ${formatTime(resultData.settledAt)}`;
    await loadCounterpartyContact();
  } else {
    summaryEl.textContent = `UNSOLD (Settled at ${formatTime(resultData.settledAt)})`;
  }
}

async function loadCounterpartyContact() {
  if (!currentUser) {
    return;
  }
  try {
    const contact = await apiRequest(`/auctions/${encodeURIComponent(auctionId)}/contact`);
    document.getElementById('contact-box').classList.remove('hidden');
    document.getElementById('contact-details').textContent = `${contact.displayName} (${contact.email})`;
  } catch (err) {
    // Only visible to seller or winner after SOLD
  }
}

function updateLastRefresh() {
  const el = document.getElementById('last-refresh');
  if (el) {
    el.textContent = 'Last refreshed: ' + formatTime(new Date().toISOString());
  }
}

async function loadAuctionDetail() {
  const seq = ++loadSeq;
  const latest = await apiRequest(`/auctions/${encodeURIComponent(auctionId)}`);
  if (seq !== loadSeq) {
    return;
  }

  auction = latest;
  if (auction.serverTime) {
    const serverMs = new Date(auction.serverTime).getTime();
    if (!Number.isNaN(serverMs)) {
      clockOffsetMs = serverMs - Date.now();
    }
  }

  renderBasicInfo();
  renderSellerAndWatchControls();
  renderPriceAndForms();
  scheduleStartRefresh();
  scheduleNextChangeRefresh();

  await Promise.allSettled([
    loadMyOffer(),
    loadBidHistory(),
    loadResultAndContact()
  ]);

  if (seq === loadSeq) {
    updateLastRefresh();
  }
}

function submitAscendingBid() {
  return submitOffer('bid-amount', 'Bid accepted!', null);
}

function submitSealedOffer() {
  return submitOffer(
    'sealed-amount',
    'Sealed offer recorded!',
    (cents) => `Submit final sealed offer of ${formatEur(cents)}? This cannot be changed.`
  );
}

function setupPageEvents() {
  document.getElementById('prev-img-btn').addEventListener('click', showPreviousImage);
  document.getElementById('next-img-btn').addEventListener('click', showNextImage);
  document.getElementById('place-bid-btn').addEventListener('click', submitAscendingBid);
  document.getElementById('buy-now-btn').addEventListener('click', submitDescendingPurchase);
  document.getElementById('sealed-btn').addEventListener('click', submitSealedOffer);
  document.getElementById('watch-btn').addEventListener('click', toggleWatch);
  document.getElementById('cancel-btn').addEventListener('click', cancelScheduledAuction);

  window.addEventListener('beforeunload', () => {
    stopScheduledStartTimer();
    stopNextChangeTimer();
    stopFinalizingPoll();
    if (countdownTimer) {
      clearInterval(countdownTimer);
      countdownTimer = null;
    }
  });
}

async function startPage() {
  setupPageEvents();
  await initNavigation('');

  if (!auctionId) {
    showBanner('Missing auction ID in URL.', true);
    return;
  }

  try {
    await loadAuctionDetail();
    startCountdownTicker();
    connectRealtime([auctionId], loadAuctionDetail);
  } catch (err) {
    showBanner(err?.message || 'Could not load auction details.', true);
  }
}

startPage();
