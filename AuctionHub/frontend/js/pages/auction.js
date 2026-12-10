const auctionId = new URLSearchParams(window.location.search).get('id');
let auction = null;
let activeIdempotencyKey = null;

function showBanner(message, isError = false) {
  const banner = document.getElementById('status-banner');
  banner.textContent = message;
  banner.className = isError ? 'notification-banner notification-error' : 'notification-banner notification-success';
}

function isCurrentUserSeller() {
  if (!currentUser || !auction) {
    return false;
  }
  return currentUser.id === auction.seller.id;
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

async function loadResultAndContact() {
  const resultBox = document.getElementById('result-box');
  const summaryEl = document.getElementById('result-summary');

  if (auction.state === 'CANCELLED') {
    resultBox.classList.remove('hidden');
    summaryEl.textContent = 'CANCELLED: ' + auction.cancellationReason;
    return;
  }

  if (auction.state !== 'ENDED' || !auction.result) {
    return;
  }

  resultBox.classList.remove('hidden');
  if (auction.result.outcome === 'SOLD') {
    summaryEl.textContent = `SOLD for ${formatEur(auction.result.winningAmountCents)} at ${formatTime(auction.result.settledAt)}`;
    await loadCounterpartyContact();
  } else {
    summaryEl.textContent = `UNSOLD (Settled at ${formatTime(auction.result.settledAt)})`;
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
}

async function submitAscendingBid() {
  const euroValue = parseFloat(document.getElementById('bid-amount').value);
  const cents = Math.round(euroValue * 100);
  if (!activeIdempotencyKey) {
    activeIdempotencyKey = generateUUID();
  }

  try {
    await apiRequest(`/auctions/${auctionId}/offers`, {
      method: 'POST',
      headers: { 'Idempotency-Key': activeIdempotencyKey },
      body: { amountCents: cents }
    });
    activeIdempotencyKey = null;
    showBanner('Bid accepted!');
    await loadAuctionDetail();
  } catch (err) {
    activeIdempotencyKey = null;
    showBanner(err.message, true);
  }
}

async function submitDescendingPurchase() {
  const confirmed = confirm(`Confirm purchase at ${formatEur(auction.currentPriceCents)}?`);
  if (!confirmed) {
    return;
  }
  if (!activeIdempotencyKey) {
    activeIdempotencyKey = generateUUID();
  }

  try {
    await apiRequest(`/auctions/${auctionId}/purchase`, {
      method: 'POST',
      headers: { 'Idempotency-Key': activeIdempotencyKey },
      body: { expectedPriceCents: auction.currentPriceCents }
    });
    activeIdempotencyKey = null;
    showBanner('Purchase successful! You won the auction.');
    await loadAuctionDetail();
  } catch (err) {
    activeIdempotencyKey = null;
    showBanner(err.message, true);
    await loadAuctionDetail();
  }
}

async function submitSealedOffer() {
  const euroValue = parseFloat(document.getElementById('sealed-amount').value);
  const cents = Math.round(euroValue * 100);
  const confirmed = confirm(`Submit final sealed offer of ${formatEur(cents)}? This cannot be changed.`);
  if (!confirmed) {
    return;
  }
  if (!activeIdempotencyKey) {
    activeIdempotencyKey = generateUUID();
  }

  try {
    await apiRequest(`/auctions/${auctionId}/offers`, {
      method: 'POST',
      headers: { 'Idempotency-Key': activeIdempotencyKey },
      body: { amountCents: cents }
    });
    activeIdempotencyKey = null;
    showBanner('Sealed offer recorded!');
    await loadAuctionDetail();
  } catch (err) {
    activeIdempotencyKey = null;
    showBanner(err.message, true);
  }
}

async function toggleWatch() {
  const method = auction.isWatching ? 'DELETE' : 'PUT';
  await apiRequest(`/auctions/${auctionId}/watch`, { method });
  await loadAuctionDetail();
}

async function cancelScheduledAuction() {
  const reason = prompt('Enter cancellation reason (10-500 characters):');
  if (!reason) {
    return;
  }
  try {
    await apiRequest(`/auctions/${auctionId}/cancel`, { method: 'POST', body: { reason } });
    await loadAuctionDetail();
  } catch (err) {
    showBanner(err.message, true);
  }
}

function setupPageEvents() {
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
