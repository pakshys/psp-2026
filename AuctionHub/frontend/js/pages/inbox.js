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

function renderSessionRow(session) {
  const currentLabel = session.isCurrent ? '<strong>(Current)</strong>' : '';
  let actionCell = 'Active';

  if (!session.isCurrent) {
    actionCell = `<button class="btn btn-danger revoke-session-btn" data-id="${session.id}">Revoke</button>`;
  }

  return `
    <tr>
      <td>${session.deviceLabel} ${currentLabel}</td>
      <td>${formatTime(session.createdAt)}</td>
      <td>${actionCell}</td>
    </tr>
  `;
}

async function loadSessions() {
  const data = await apiRequest('/sessions');
  let rowsHtml = '';
  for (const session of data.items) {
    rowsHtml += renderSessionRow(session);
  }
  document.getElementById('sessions-body').innerHTML = rowsHtml;
}

async function revokeSession(id) {
  if (!confirm('Revoke this device session?')) {
    return;
  }
  await apiRequest(`/sessions/${id}`, { method: 'DELETE' });
  await loadSessions();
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

function handleSessionsTableClick(event) {
  const revokeBtn = event.target.closest('.revoke-session-btn');
  if (revokeBtn) {
    revokeSession(revokeBtn.dataset.id);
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
  document.getElementById('sessions-body').addEventListener('click', handleSessionsTableClick);
}

async function startPage() {
  setupPageEvents();
  await initNavigation('inbox');
  if (!currentUser) {
    window.location.href = 'login.html';
    return;
  }
  await loadNotifications();
  await loadSessions();
}

startPage();
