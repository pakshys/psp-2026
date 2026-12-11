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
  if (auctionIds.length > 0) {
    query = '?auctionIds=' + auctionIds.join(',');
  }

  const source = new EventSource('/api/v1/events' + query);

  source.addEventListener('auction.updated', () => {
    if (onUpdateCallback) {
      onUpdateCallback();
    }
  });

  source.addEventListener('inbox.updated', () => {
    updateUnreadCount();
    if (onUpdateCallback) {
      onUpdateCallback();
    }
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
