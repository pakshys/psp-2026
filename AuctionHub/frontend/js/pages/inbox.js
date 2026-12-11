let unreadOnly = false;

function renderNotificationCard(notif) {
  const borderColor = notif.readAt ? '#8d8d8d' : '#0f62fe';
  let markReadButton = '';

  if (!notif.readAt) {
    markReadButton = `<button class="btn btn-tertiary mark-read-btn" data-id="${notif.id}">Mark Read</button>`;
  }

  return `
    <div class="tile" style="border-left: 4px solid ${borderColor};">
      <div style="display:flex; justify-content:space-between;">
        <strong>${notif.title}</strong>
        <span style="font-size:12px; color:#525252;">${formatTime(notif.createdAt)}</span>
      </div>
      <p style="margin:8px 0;">${notif.body}</p>
      <button class="btn btn-primary open-notif-btn" data-id="${notif.id}" data-auction-id="${notif.auctionId}">Open Auction</button>
      ${markReadButton}
    </div>
  `;
}

async function loadNotifications() {
  const data = await apiRequest(`/notifications?unreadOnly=${unreadOnly}`);
  const listEl = document.getElementById('notif-list');

  if (data.items.length === 0) {
    listEl.innerHTML = '<div class="tile">No notifications to display.</div>';
    return;
  }

  let html = '';
  for (const notif of data.items) {
    html += renderNotificationCard(notif);
  }
  listEl.innerHTML = html;
}

async function markRead(id) {
  await apiRequest(`/notifications/${id}/read`, { method: 'PUT', body: {} });
  await updateUnreadCount();
  await loadNotifications();
}

async function openNotification(id, auctionId) {
  await apiRequest(`/notifications/${id}/read`, { method: 'PUT', body: {} });
  window.location.href = `auction.html?id=${auctionId}`;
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
  await initNavigation('inbox');
  if (!currentUser) {
    window.location.href = 'login.html?return=inbox.html';
    return;
  }
  await loadNotifications();
}

startPage();
