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
    listEl.innerHTML =
      `<div class="tile notification-banner notification-error">${escapeHtml(err?.message || 'Could not load notifications.')}</div>`;
  }
}

async function markRead(id) {
  try {
    await apiRequest(`/notifications/${encodeURIComponent(id)}/read`, { method: 'PUT', body: {} });
    await updateUnreadCount();
    await loadNotifications();
  } catch (err) {
    showNotice('notif-list', err?.message || 'Could not mark notification as read.', true);
  }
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

function handleNotificationListClick(event) {
  const markBtn = event.target.closest('.mark-read-btn');
  if (markBtn) {
    markRead(markBtn.dataset.id);
    return;
  }

  const openBtn = event.target.closest('.open-notif-btn');
  if (openBtn) {
    openNotification(openBtn.dataset.id, openBtn.dataset.auctionId);
  }
}

function setupPageEvents() {
  document.getElementById('filter-all').addEventListener('click', () => {
    unreadOnly = false;
    loadNotifications();
  });

  document.getElementById('filter-unread').addEventListener('click', () => {
    unreadOnly = true;
    loadNotifications();
  });

  document.getElementById('notif-list').addEventListener('click', handleNotificationListClick);
}

async function startPage() {
  setupPageEvents();
  if (!(await requireLogin('inbox'))) {
    return;
  }
  await loadNotifications();
}

startPage();
