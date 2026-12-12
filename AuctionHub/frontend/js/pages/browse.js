let nextCursor = null;
let currentCursor = null;
let pollTimer = null;

function buildFilterQuery(cursor) {
  const params = new URLSearchParams();
  const searchText = document.getElementById('q').value.trim();
  const category = document.getElementById('category').value;
  const type = document.getElementById('type').value;
  const state = document.getElementById('state').value;

  if (searchText) {
    params.set('q', searchText);
  }
  if (category) {
    params.set('category', category);
  }
  if (type) {
    params.set('type', type);
  }
  if (state) {
    params.set('state', state);
  }
  if (cursor) {
    params.set('cursor', cursor);
  }

  return params.toString();
}

function getPriceLabel(item) {
  if (item.type === 'SEALED') {
    return 'Hidden (Sealed)';
  }
  return formatEur(item.currentPriceCents);
}

function renderAuctionCard(item) {
  const stateClass = 'tag-' + String(item.state || '').toLowerCase();
  const priceText = getPriceLabel(item);
  const images = getImageItems(item.images);
  const imageHtml = images.length > 0
    ? `<img src="${escapeHtml(images[0].url)}" alt="${escapeHtml(item.title)}" class="auction-gallery-img">`
    : '';

  return `
    <div class="tile">
      ${imageHtml}
      <div class="card-header-row">
        <span class="tag">${escapeHtml(item.type)}</span>
        <span class="tag ${stateClass}">${escapeHtml(item.state)}</span>
      </div>
      <h3>${escapeHtml(item.title)}</h3>
      <p class="card-category">${escapeHtml(item.category)}</p>
      <p class="card-price"><strong>Price:</strong> ${escapeHtml(priceText)}</p>
      <p class="card-ends">Ends: ${escapeHtml(formatTime(item.endAt))}</p>
      <a href="/pages/auction.html?id=${encodeURIComponent(item.id)}" class="btn btn-primary btn-full">Open Auction</a>
    </div>
  `;
}

function renderAuctionList(items) {
  const listElement = document.getElementById('auction-list');

  if (!items || items.length === 0) {
    listElement.innerHTML = '<div class="tile">No auctions found matching your filters.</div>';
    return;
  }

  listElement.innerHTML = items.map(renderAuctionCard).join('');
}

async function loadAuctions(cursor = null) {
  currentCursor = cursor;
  const queryString = buildFilterQuery(cursor);
  try {
    const data = await apiRequest(`/auctions?${queryString}`);
    nextCursor = data.nextCursor;
    document.getElementById('next-page-btn').disabled = !nextCursor;
    renderAuctionList(data.items);
  } catch (err) {
    document.getElementById('auction-list').innerHTML =
      `<div class="tile notification-banner notification-error">${escapeHtml(err?.message || 'Could not load auctions.')}</div>`;
  }
}

function resetFiltersAndReload() {
  document.getElementById('q').value = '';
  document.getElementById('category').value = '';
  document.getElementById('type').value = '';
  document.getElementById('state').value = '';
  loadAuctions(null);
}

function startPolling() {
  if (pollTimer) {
    clearInterval(pollTimer);
  }
  pollTimer = setInterval(() => {
    if (!currentCursor) {
      loadAuctions(null);
    }
  }, 5000);
}

function setupPageEvents() {
  document.getElementById('search-btn').addEventListener('click', () => {
    loadAuctions(null);
  });

  document.getElementById('reset-page-btn').addEventListener('click', resetFiltersAndReload);

  document.getElementById('next-page-btn').addEventListener('click', () => {
    loadAuctions(nextCursor);
  });
}

async function startPage() {
  setupPageEvents();
  await initNavigation('browse');
  await loadAuctions(null);
  startPolling();
}

startPage();
