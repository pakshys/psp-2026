import { apiRequest } from '../core/api.js';
import { bootPage } from '../core/page.js';
import { onRealtime } from '../core/realtime.js';
import { getCurrentUser } from '../core/session.js';
import { formatEur } from '../lib/money.js';
import { auctionState } from './auction/state.js';
import { canCancel, canParticipate, canWatch, isSeller } from './auction/permissions.js';
import { showNextImage, showPreviousImage } from './auction/gallery.js';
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
import {
  renderActionControls,
  renderAuctionCountdown,
  renderBasicInfo,
  renderBidHistory,
  renderCounterpartyContact,
  renderLastRefresh,
  renderMyOffer,
  renderPendingResultBanner,
  renderPriceAndForms,
  renderResultSummary,
  showAuctionBanner
} from './auction/render.js';
import {
  cancelAuctionAction,
  submitDescendingPurchaseAction,
  submitOfferAction,
  toggleWatchAction
} from './auction/actions.js';

function auctionPath(suffix = '') {
  return `/auctions/${encodeURIComponent(auctionState.id)}${suffix}`;
}

async function loadMyOfferSection() {
  const { auction } = auctionState;
  if (!getCurrentUser() || isSeller(getCurrentUser(), auction)) {
    return;
  }
  if (auction.type !== 'ASCENDING' && auction.type !== 'SEALED') {
    return;
  }
  const myOffer = await apiRequest(auctionPath('/my-offer'));
  renderMyOffer(auction, myOffer);
}

async function loadBidHistorySection() {
  if (auctionState.auction.type !== 'ASCENDING') {
    return;
  }
  const historyData = await apiRequest(auctionPath('/offers'));
  renderBidHistory(historyData);
}

async function loadCounterpartyContactSection() {
  if (!getCurrentUser()) {
    return;
  }
  try {
    const contact = await apiRequest(auctionPath('/contact'));
    renderCounterpartyContact(contact);
  } catch (err) {
    // Only visible to seller or winner after SOLD
  }
}

async function loadResultSection() {
  const { auction } = auctionState;

  if (auction.state === 'FINALIZING') {
    startFinalizingPoll(loadAuctionDetail);
    renderPendingResultBanner();
    return;
  }

  stopFinalizingPoll();

  if (auction.state === 'CANCELLED' || auction.state === 'ENDED') {
    stopScheduledStartTimer();
    stopNextChangeTimer();
  }

  if (auction.state === 'CANCELLED') {
    renderResultSummary(auction, null);
    return;
  }

  if (auction.state !== 'ENDED') {
    return;
  }

  let resultData = auction.result || null;
  if (!resultData) {
    try {
      const res = await apiRequest(auctionPath('/result'));
      resultData = res?.result || null;
    } catch (err) {
      resultData = null;
    }
  }

  renderResultSummary(auction, resultData);
  if (resultData?.outcome === 'SOLD') {
    await loadCounterpartyContactSection();
  }
}

async function loadAuctionDetail() {
  const seq = ++auctionState.loadSeq;
  const latest = await apiRequest(auctionPath());
  if (seq !== auctionState.loadSeq) {
    return;
  }

  auctionState.auction = latest;
  const user = getCurrentUser();
  syncClockOffset(latest.serverTime);

  renderBasicInfo(latest);
  renderActionControls(latest, canWatch(user, latest), canCancel(user, latest));
  renderPriceAndForms(latest, canParticipate(user, latest));
  scheduleStartRefresh(latest, loadAuctionDetail);
  scheduleNextChangeRefresh(latest, loadAuctionDetail);

  await Promise.allSettled([
    loadMyOfferSection(),
    loadBidHistorySection(),
    loadResultSection()
  ]);

  if (seq === auctionState.loadSeq) {
    renderLastRefresh();
  }
}

function setupPageEvents() {
  const currentTitle = () => auctionState.auction?.title || '';

  document.getElementById('prev-img-btn').addEventListener('click', () => showPreviousImage(currentTitle()));
  document.getElementById('next-img-btn').addEventListener('click', () => showNextImage(currentTitle()));

  document.getElementById('place-bid-btn').addEventListener('click', () => {
    submitOfferAction('bid-amount', 'Bid accepted!', null, loadAuctionDetail);
  });

  document.getElementById('buy-now-btn').addEventListener('click', () => {
    submitDescendingPurchaseAction(loadAuctionDetail);
  });

  document.getElementById('sealed-btn').addEventListener('click', () => {
    submitOfferAction(
      'sealed-amount',
      'Sealed offer recorded!',
      (cents) => `Submit final sealed offer of ${formatEur(cents)}? This cannot be changed.`,
      loadAuctionDetail
    );
  });

  document.getElementById('watch-btn').addEventListener('click', () => {
    toggleWatchAction(loadAuctionDetail);
  });

  document.getElementById('cancel-btn').addEventListener('click', () => {
    cancelAuctionAction(loadAuctionDetail);
  });

  window.addEventListener('beforeunload', stopAllAuctionTimers);

  onRealtime('auction.updated', loadAuctionDetail);
  onRealtime('sync.required', loadAuctionDetail);
}

async function initPage() {
  if (!auctionState.id) {
    showAuctionBanner('Missing auction ID in URL.', true);
    return;
  }

  try {
    await loadAuctionDetail();
    startCountdownTicker(() => renderAuctionCountdown(auctionState.auction));
  } catch (err) {
    showAuctionBanner(err?.message || 'Could not load auction details.', true);
  }
}

bootPage({
  nav: '',
  realtime: { auctionIds: auctionState.id ? [auctionState.id] : [] },
  setup: setupPageEvents,
  init: initPage
});
