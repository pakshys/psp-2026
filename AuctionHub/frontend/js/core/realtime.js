import { API_BASE } from './api.js';
import { getCurrentUser } from './session.js';

const EVENTS = ['auction.updated', 'inbox.updated', 'sync.required'];
const listeners = new Map();
let source = null;

function setLiveStatusText(message) {
  const el = document.getElementById('live-status');
  if (el) {
    el.textContent = message;
  }
}

export function onRealtime(event, fn) {
  if (!listeners.has(event)) {
    listeners.set(event, new Set());
  }
  listeners.get(event).add(fn);
}

export function startRealtime({ auctionIds = [] } = {}) {
  if (source) return;
  if (!getCurrentUser()) {
    setLiveStatusText('Sign in for live updates');
    return;
  }

  const query = auctionIds.length ? '?auctionIds=' + encodeURIComponent(auctionIds.join(',')) : '';
  source = new EventSource(`${API_BASE}/events${query}`);

  for (const name of EVENTS) {
    source.addEventListener(name, () => listeners.get(name)?.forEach((fn) => fn()));
  }
  source.onopen = () => setLiveStatusText('Live updates connected');
  source.onerror = () => setLiveStatusText('Live updates disconnected; reconnecting...');
}
