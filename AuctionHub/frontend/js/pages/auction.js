const auctionId = new URLSearchParams(window.location.search).get('id');
let auction = null;
let activeIdempotencyKey = null;
let finalizingTimer = null;
let galleryImages = [];
let currentImageIndex = 0;

function showBanner(message, isError = false) {
  const banner = document.getElementById('status-banner');
  banner.textContent = message;
  banner.className = isError ? 'notification-banner notification-error' : 'notification-banner notification-success';
}

function setActionButtonsDisabled(disabled) {
  const ids = ['place-bid-btn', 'buy-now-btn', 'sealed-btn', 'watch-btn', 'cancel-btn'];
  for (const id of ids) {
    const btn = document.getElementById(id);
    if (btn) {
      btn.disabled = disabled;
    }
  }
}

function isCurrentUserSeller() {
  if (!currentUser || !auction) {
    return false;
  }
  return currentUser.id === auction.seller.id;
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

  if (currentImageIndex < 0) {
    currentImageIndex = 0;
  }
  if (currentImageIndex >= galleryImages.length) {
    currentImageIndex = galleryImages.length - 1;
  }

  const activeImage = galleryImages[currentImageIndex];
  galleryEl.classList.remove('hidden');
  imgEl.src = activeImage.url;
  imgEl.alt = auction && auction.title ? auction.title : 'Auction image';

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
  galleryImages = getImageItems(auction.images);
  if (currentImageIndex >= galleryImages.length) {
    currentImageIndex = 0;
  }
  updateGalleryDisplay();
}

function renderCountdown() {
  const countdownEl = document.getElementById('auc-countdown');
  if (!countdownEl) {
    return;
  }

  if (auction.state === 'SCHEDULED') {
    countdownEl.textContent = 'Starts in: ' + formatCountdown(auction.startAt, auction.serverTime);
    return;
  }

  if (auction.state === 'ACTIVE') {
    countdownEl.textContent = 'Ends in: ' + formatCountdown(auction.endAt, auction.serverTime);
    return;
  }

  countdownEl.textContent = '';
}

function renderBasicInfo() {
  document.getElementById('auc-type').textContent = auction.type;
  document.getElementById('auc-state').textContent = auction.state;
  document.getElementById('auc-state').className = 'tag tag-' + auction.state.toLowerCase();
  document.getElementById('auc-title').textContent = auction.title;
  document.getElementById('auc-seller').textContent = auction.seller.displayName;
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

  if (isSeller && auction.state === 'SCHEDULED') {
    cancelBtn.classList.remove('hidden');
  } else {
    cancelBtn.classList.add('hidden');
  }
}

function renderPriceAndForms() {
  const priceEl = document.getElementById('price-info');

  if (auction.type === 'ASCENDING') {
    priceEl.textContent = `Current: ${formatEur(auction.currentPriceCents)} (Min next bid: ${formatEur(auction.minimumBidCents)})`;
  } else if (auction.type === 'DESCENDING') {
    if (auction.state === 'ACTIVE') {
      priceEl.textContent = `Current Price: ${formatEur(auction.currentPriceCents)}`;
    } else {
      priceEl.textContent = `Start: ${formatEur(auction.pricing.startingPriceCents)} | Floor: ${formatEur(auction.pricing.floorPriceCents)}`;
    }
  } else {
    priceEl.textContent = `Minimum Sealed Offer: ${formatEur(auction.pricing.minimumOfferCents)}`;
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
  const myOffer = await apiRequest(`/auctions/${auctionId}/my-offer`);
  const infoEl = document.getElementById('my-offer-info');

  if (myOffer && myOffer.offer) {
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
  const historyData = await apiRequest(`/auctions/${auctionId}/offers`);

  let rowsHtml = '';
  for (const offer of historyData.items) {
    rowsHtml += `<tr><td>#${offer.sequence}</td><td>${formatEur(offer.amountCents)}</td><td>${formatTime(offer.acceptedAt)}</td></tr>`;
  }
  document.getElementById('history-body').innerHTML = rowsHtml;
}

function stopFinalizingPoll() {
  if (finalizingTimer) {
    clearInterval(finalizingTimer);
    finalizingTimer = null;
  }
}

function startFinalizingPoll() {
  if (finalizingTimer) {
    return;
  }
  finalizingTimer = setInterval(async () => {
    try {
      await loadAuctionDetail();
    } catch (err) {
      // Keep polling until settled
    }
  }, 3000);
}

async function loadResultAndContact() {
  const resultBox = document.getElementById('result-box');
  const summaryEl = document.getElementById('result-summary');

  if (auction.state === 'FINALIZING') {
    stopFinalizingPoll();
    startFinalizingPoll();
    resultBox.classList.remove('hidden');
    summaryEl.textContent = 'Result pending';
    return;
  }

  stopFinalizingPoll();

  if (auction.state === 'CANCELLED') {
    resultBox.classList.remove('hidden');
    summaryEl.textContent = 'CANCELLED: ' + auction.cancellationReason;
    return;
  }

  if (auction.state !== 'ENDED') {
    return;
  }

  let resultData = auction.result;
  if (!resultData) {
    try {
      const res = await apiRequest(`/auctions/${auctionId}/result`);
      resultData = res ? res.result : null;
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
    const contact = await apiRequest(`/auctions/${auctionId}/contact`);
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
  auction = await apiRequest(`/auctions/${auctionId}`);
  renderBasicInfo();
  renderSellerAndWatchControls();
  renderPriceAndForms();
  await loadMyOffer();
  await loadBidHistory();
  await loadResultAndContact();
  updateLastRefresh();
}

function ensureIdempotencyKey() {
  if (!activeIdempotencyKey) {
    activeIdempotencyKey = generateUUID();
  }
  return activeIdempotencyKey;
}

async function submitAscendingBid() {
  const euroValue = parseFloat(document.getElementById('bid-amount').value);
  const cents = Math.round(euroValue * 100);
  const key = ensureIdempotencyKey();

  setActionButtonsDisabled(true);
  try {
    await apiRequest(`/auctions/${auctionId}/offers`, {
      method: 'POST',
      headers: { 'Idempotency-Key': key },
      body: { amountCents: cents }
    });
    activeIdempotencyKey = null;
    showBanner('Bid accepted!');
    await loadAuctionDetail();
  } catch (err) {
    showBanner(err.message + ' (You can retry with the same request ID.)', true);
  } finally {
    setActionButtonsDisabled(false);
  }
}

async function submitDescendingPurchase() {
  const currentPrice = auction.currentPriceCents;
  const confirmed = confirm(`Confirm purchase at ${formatEur(currentPrice)}?`);
  if (!confirmed) {
    return;
  }
  const key = ensureIdempotencyKey();

  setActionButtonsDisabled(true);
  try {
    await apiRequest(`/auctions/${auctionId}/purchase`, {
      method: 'POST',
      headers: { 'Idempotency-Key': key },
      body: { expectedPriceCents: currentPrice }
    });
    activeIdempotencyKey = null;
    showBanner('Purchase successful! You won the auction.');
    await loadAuctionDetail();
  } catch (err) {
    await loadAuctionDetail();
    if (err.code === 'PRICE_CHANGED') {
      const updatedCents = err.details && typeof err.details.currentPriceCents === 'number'
        ? err.details.currentPriceCents
        : auction.currentPriceCents;
      const retryConfirmed = confirm(`Price changed to ${formatEur(updatedCents)}. Confirm purchase at this new price?`);
      if (retryConfirmed) {
        try {
          await apiRequest(`/auctions/${auctionId}/purchase`, {
            method: 'POST',
            headers: { 'Idempotency-Key': key },
            body: { expectedPriceCents: updatedCents }
          });
          activeIdempotencyKey = null;
          showBanner('Purchase successful! You won the auction.');
          await loadAuctionDetail();
          return;
        } catch (secondErr) {
          showBanner(secondErr.message, true);
          return;
        }
      }
    }
    showBanner(err.message || 'Purchase could not be completed.', true);
  } finally {
    setActionButtonsDisabled(false);
  }
}

async function submitSealedOffer() {
  const euroValue = parseFloat(document.getElementById('sealed-amount').value);
  const cents = Math.round(euroValue * 100);
  const confirmed = confirm(`Submit final sealed offer of ${formatEur(cents)}? This cannot be changed.`);
  if (!confirmed) {
    return;
  }
  const key = ensureIdempotencyKey();

  setActionButtonsDisabled(true);
  try {
    await apiRequest(`/auctions/${auctionId}/offers`, {
      method: 'POST',
      headers: { 'Idempotency-Key': key },
      body: { amountCents: cents }
    });
    activeIdempotencyKey = null;
    showBanner('Sealed offer recorded!');
    await loadAuctionDetail();
  } catch (err) {
    showBanner(err.message + ' (You can retry with the same request ID.)', true);
  } finally {
    setActionButtonsDisabled(false);
  }
}

async function toggleWatch() {
  const method = auction.isWatching ? 'DELETE' : 'PUT';
  setActionButtonsDisabled(true);
  try {
    await apiRequest(`/auctions/${auctionId}/watch`, { method });
    await loadAuctionDetail();
  } finally {
    setActionButtonsDisabled(false);
  }
}

async function cancelScheduledAuction() {
  const reason = prompt('Enter cancellation reason (10-500 characters):');
  if (!reason) {
    return;
  }
  setActionButtonsDisabled(true);
  try {
    await apiRequest(`/auctions/${auctionId}/cancel`, { method: 'POST', body: { reason } });
    await loadAuctionDetail();
  } catch (err) {
    showBanner(err.message, true);
  } finally {
    setActionButtonsDisabled(false);
  }
}

function setupPageEvents() {
  document.getElementById('prev-img-btn').addEventListener('click', showPreviousImage);
  document.getElementById('next-img-btn').addEventListener('click', showNextImage);
  document.getElementById('place-bid-btn').addEventListener('click', submitAscendingBid);
  document.getElementById('buy-now-btn').addEventListener('click', submitDescendingPurchase);
  document.getElementById('sealed-btn').addEventListener('click', submitSealedOffer);
  document.getElementById('watch-btn').addEventListener('click', toggleWatch);
  document.getElementById('cancel-btn').addEventListener('click', cancelScheduledAuction);
}

async function startPage() {
  setupPageEvents();
  await initNavigation('');

  if (!auctionId) {
    showBanner('Missing auction ID in URL.', true);
    return;
  }

  await loadAuctionDetail();
  connectRealtime([auctionId], loadAuctionDetail);
}

startPage();
