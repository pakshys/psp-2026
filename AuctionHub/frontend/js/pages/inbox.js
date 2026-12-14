import { apiRequest } from '../core/api.js';
import { bootPage } from '../core/page.js';
import { updateUnreadCount } from '../core/nav.js';
import { attempt, delegate, escapeHtml, showNotice } from '../lib/dom.js';
import { formatTime } from '../lib/datetime.js';

let unreadOnly = false;

function updateFilterButtons() {
  document.getElementById('filter-all').className = unreadOnly ? 'btn btn-tertiary' : 'btn btn-primary';
  document.getElementById('filter-unread').className = unreadOnly ? 'btn btn-primary' : 'btn btn-tertiary';
}

function renderNotificationCard(notif) {
  const stateClass = notif.readAt ? 'notif-card-read' : 'notif-card-unread';
  const markReadButton = !notif.readAt
    ? `<button type="button" class="btn btn-tertiary mark-read-btn" data-id="${escapeHtml(notif.id)}">Mark Read</button>`
    : '';
  const openAuctionButton = notif.auctionId
    ? `<button type="button" class="btn btn-primary open-notif-btn" data-id="${escapeHtml(notif.id)}" data-auction-id="${escapeHtml(notif.auctionId)}">Open Auction</button>`
    : '';

  return `
    <div class="tile notif-card ${stateClass}">
      <div class="notif-card-header">
        <strong>${escapeHtml(notif.title)}</strong>
        <span class="notif-card-time">${escapeHtml(formatTime(notif.createdAt))}</span>
      </div>
      <p class="notif-card-body">${escapeHtml(notif.body)}</p>
      ${openAuctionButton}
      ${markReadButton}
    </div>
  `;
}

async function loadNotifications() {
  updateFilterButtons();
  const listEl = document.getElementById('notif-list');

  try {
    const data = await apiRequest(`/notifications?unreadOnly=${unreadOnly}`);
    if (!data.items || data.items.length === 0) {
      listEl.innerHTML = '<div class="tile">No notifications to display.</div>';
      return;
    }
    listEl.innerHTML = data.items.map(renderNotificationCard).join('');
  } catch (err) {
    const msg = escapeHtml(err?.message || 'Could not load notifications.');
    listEl.innerHTML = `<div class="tile notification-banner notification-error">${msg}</div>`;
  }
}

function markRead(id) {
  return attempt(async () => {
    await apiRequest(`/notifications/${encodeURIComponent(id)}/read`, { method: 'PUT', body: {} });
    await updateUnreadCount();
    await loadNotifications();
  }, (text, isError) => showNotice('notif-list', text, isError), 'Could not mark notification as read.');
}

async function openNotification(id, auctionId) {
  if (!auctionId || auctionId === 'null') {
    return;
  }

  try {
    await apiRequest(`/notifications/${encodeURIComponent(id)}/read`, { method: 'PUT', body: {} });
  } catch (err) {
    // Still navigate to the auction page
  } finally {
    window.location.href = `/pages/auction.html?id=${encodeURIComponent(auctionId)}`;
  }
}

function setFilter(onlyUnread) {
  unreadOnly = onlyUnread;
  loadNotifications();
}

function setupPageEvents() {
  document.getElementById('filter-all').addEventListener('click', () => setFilter(false));
  document.getElementById('filter-unread').addEventListener('click', () => setFilter(true));

  delegate('notif-list', '.mark-read-btn', (btn) => markRead(btn.dataset.id));
  delegate('notif-list', '.open-notif-btn', (btn) => openNotification(btn.dataset.id, btn.dataset.auctionId));
}

bootPage({
  nav: 'inbox',
  requireAuth: true,
  setup: setupPageEvents,
  init: loadNotifications
});
