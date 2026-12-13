import { API_BASE } from './api.js';
import { getCurrentUser } from './session.js';
import { updateUnreadCount } from './nav.js';

function setLiveStatusText(message) {
  const statusEl = document.getElementById('live-status');
  if (statusEl) {
    statusEl.textContent = message;
  }
}

export function connectRealtime(auctionIds, onUpdateCallback) {
  if (!getCurrentUser()) {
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
