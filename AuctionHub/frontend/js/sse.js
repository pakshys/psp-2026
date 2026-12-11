function setLiveStatusText(message) {
  const statusEl = document.getElementById('live-status');
  if (statusEl) {
    statusEl.textContent = message;
  }
}

function connectRealtime(auctionIds, onUpdateCallback) {
  if (!currentUser) {
    setLiveStatusText('Sign in for live updates');
    return null;
  }

  let query = '';
  if (Array.isArray(auctionIds) && auctionIds.length > 0) {
    query = '?auctionIds=' + encodeURIComponent(auctionIds.join(','));
  }

  const source = new EventSource(`${API_BASE}/events${query}`);

  source.addEventListener('auction.updated', () => {
    if (onUpdateCallback) {
      onUpdateCallback();
    }
  });

  source.addEventListener('inbox.updated', () => {
    updateUnreadCount();
  });

  source.addEventListener('sync.required', () => {
    if (onUpdateCallback) {
      onUpdateCallback();
    }
  });

  source.onopen = () => {
    setLiveStatusText('Live updates connected');
  };

  source.onerror = () => {
    setLiveStatusText('Live updates disconnected; reconnecting...');
  };

  return source;
}
