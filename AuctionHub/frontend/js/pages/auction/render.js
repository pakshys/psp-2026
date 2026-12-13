import { escapeHtml, showNotice } from '../../lib/dom.js';
import { formatEur } from '../../lib/money.js';
import { formatCountdown, formatTime } from '../../lib/datetime.js';
import { resetGalleryState } from './gallery.js';
import { getAdjustedNowMs } from './timers.js';

export function showAuctionBanner(message, isError = false) {
  showNotice('status-banner', message, isError);
}

export function renderAuctionCountdown(auction) {
  const countdownEl = document.getElementById('auc-countdown');
  if (!countdownEl || !auction) {
    return;
  }

  const nowAdjusted = getAdjustedNowMs();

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

export function renderBasicInfo(auction) {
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
  resetGalleryState(auction.images, auction.title);
  renderAuctionCountdown(auction);
}

export function renderActionControls(auction, canWatch, canCancel) {
  const watchBtn = document.getElementById('watch-btn');
  const cancelBtn = document.getElementById('cancel-btn');

  if (canWatch) {
    watchBtn.classList.remove('hidden');
    watchBtn.textContent = auction.isWatching ? 'Unwatch' : 'Watch Auction';
  } else {
    watchBtn.classList.add('hidden');
  }

  cancelBtn.classList.toggle('hidden', !canCancel);
  if (canCancel) {
    cancelBtn.textContent = auction.state === 'ACTIVE' ? 'Cancel Active Auction' : 'Cancel Scheduled Auction';
  }
}

function formatPriceSummary(auction) {
  if (auction.type === 'ASCENDING') {
    return `Current: ${formatEur(auction.currentPriceCents)} (Min next bid: ${formatEur(auction.minimumBidCents)})`;
  }

  if (auction.type === 'DESCENDING') {
    if (auction.state === 'ACTIVE') {
      return `Current Price: ${formatEur(auction.currentPriceCents)}`;
    }
    return `Start: ${formatEur(auction.pricing?.startingPriceCents)} | Floor: ${formatEur(auction.pricing?.floorPriceCents)}`;
  }

  return `Minimum Sealed Offer: ${formatEur(auction.pricing?.minimumOfferCents)}`;
}

export function renderPriceAndForms(auction, canParticipate) {
  const priceEl = document.getElementById('price-info');
  priceEl.textContent = formatPriceSummary(auction);

  document.getElementById('ascending-box').classList.toggle('hidden', !(canParticipate && auction.type === 'ASCENDING'));
  document.getElementById('descending-box').classList.toggle('hidden', !(canParticipate && auction.type === 'DESCENDING'));
  document.getElementById('sealed-box').classList.toggle('hidden', !(canParticipate && auction.type === 'SEALED'));
}

export function renderMyOffer(auction, myOfferData) {
  const infoEl = document.getElementById('my-offer-info');
  if (!infoEl) {
    return;
  }

  if (myOfferData?.offer) {
    infoEl.textContent = 'Your submitted offer: ' + formatEur(myOfferData.offer.amountCents);
    return;
  }

  if (auction.type === 'SEALED') {
    infoEl.textContent = 'No offer submitted';
    return;
  }

  infoEl.textContent = 'You have not submitted an offer.';
}

export function renderBidHistory(historyData) {
  document.getElementById('history-box').classList.remove('hidden');
  const rows = (historyData.items || [])
    .map((offer) => (
      `<tr><td>#${escapeHtml(offer.sequence)}</td><td>${escapeHtml(formatEur(offer.amountCents))}</td><td>${escapeHtml(formatTime(offer.acceptedAt))}</td></tr>`
    ))
    .join('');
  document.getElementById('history-body').innerHTML = rows;
}

export function renderCounterpartyContact(contact) {
  document.getElementById('contact-box').classList.remove('hidden');
  document.getElementById('contact-details').textContent = `${contact.displayName} (${contact.email})`;
}

export function renderResultSummary(auction, resultData) {
  const resultBox = document.getElementById('result-box');
  const summaryEl = document.getElementById('result-summary');

  if (auction.state === 'CANCELLED') {
    resultBox.classList.remove('hidden');
    summaryEl.textContent = 'CANCELLED: ' + (auction.cancellationReason || '');
    return;
  }

  if (auction.state !== 'ENDED') {
    return;
  }

  resultBox.classList.remove('hidden');
  if (!resultData) {
    summaryEl.textContent = 'Result pending';
    return;
  }

  if (resultData.outcome === 'SOLD') {
    summaryEl.textContent = `SOLD for ${formatEur(resultData.winningAmountCents)} at ${formatTime(resultData.settledAt)}`;
    return;
  }

  summaryEl.textContent = `UNSOLD (Settled at ${formatTime(resultData.settledAt)})`;
}

export function renderPendingResultBanner() {
  const resultBox = document.getElementById('result-box');
  const summaryEl = document.getElementById('result-summary');
  resultBox.classList.remove('hidden');
  summaryEl.textContent = 'Result pending';
}

export function renderLastRefresh() {
  const el = document.getElementById('last-refresh');
  if (el) {
    el.textContent = 'Last refreshed: ' + formatTime(new Date().toISOString());
  }
}
