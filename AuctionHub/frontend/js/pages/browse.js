let nextCursor = null;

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
  const stateClass = 'tag-' + item.state.toLowerCase();
  const priceText = getPriceLabel(item);
  const images = getImageItems(item.images);
  let imageHtml = '';

  if (images.length > 0) {
    imageHtml = `<img src="${images[0].url}" alt="${item.title}" style="width:100%; height:160px; object-fit:cover; border-radius:4px; margin-bottom:12px;">`;
  }

  return `
    <div class="tile">
      ${imageHtml}
      <div style="display:flex; justify-content:space-between; margin-bottom:8px;">
        <span class="tag">${item.type}</span>
        <span class="tag ${stateClass}">${item.state}</span>
      </div>
      <h3>${item.title}</h3>
      <p style="color:#525252; font-size:12px; margin-bottom:12px;">${item.category}</p>
      <p><strong>Price:</strong> ${priceText}</p>
      <p style="font-size:12px; margin-bottom:16px;">Ends: ${formatTime(item.endAt)}</p>
      <a href="pages/auction.html?id=${item.id}" class="btn btn-primary" style="width:100%;">Open Auction</a>
    </div>
  `;
}

function renderAuctionList(items) {
  const listElement = document.getElementById('auction-list');

  if (items.length === 0) {
    listElement.innerHTML = '<div class="tile">No auctions found matching your filters.</div>';
    return;
  }

  let html = '';
  for (const item of items) {
    html += renderAuctionCard(item);
  }
  listElement.innerHTML = html;
}

async function loadAuctions(cursor = null) {
  const queryString = buildFilterQuery(cursor);
  const data = await apiRequest(`/auctions?${queryString}`);

  nextCursor = data.nextCursor;
  document.getElementById('next-page-btn').disabled = !nextCursor;
  renderAuctionList(data.items);
}

function setupPageEvents() {
  document.getElementById('search-btn').addEventListener('click', () => {
    loadAuctions(null);
  });

  document.getElementById('reset-page-btn').addEventListener('click', () => {
    loadAuctions(null);
  });

  document.getElementById('next-page-btn').addEventListener('click', () => {
    loadAuctions(nextCursor);
  });
}

async function startPage() {
  setupPageEvents();
  await initNavigation('browse');
  await loadAuctions();

  if (!currentUser) {
    setInterval(() => {
      loadAuctions(null);
    }, 5000);
  }
}

startPage();
