function renderUserRow(user) {
  const statusBadge = user.blockedAt
    ? '<span class="tag tag-cancelled">BLOCKED</span>'
    : '<span class="tag tag-active">ACTIVE</span>';

  let actionButton = '—';
  if (user.role !== 'ADMIN') {
    if (user.blockedAt) {
      actionButton = `<button class="btn btn-secondary unblock-user-btn" data-id="${user.id}">Unblock</button>`;
    } else {
      actionButton = `<button class="btn btn-danger block-user-btn" data-id="${user.id}">Block</button>`;
    }
  }

  return `
    <tr>
      <td>${user.displayName}</td>
      <td>${user.email}</td>
      <td>${user.role}</td>
      <td>${statusBadge}</td>
      <td>${actionButton}</td>
    </tr>
  `;
}

async function loadUsers() {
  const data = await apiRequest('/admin/users');
  let rowsHtml = '';
  for (const user of data.items) {
    rowsHtml += renderUserRow(user);
  }
  document.getElementById('admin-users-body').innerHTML = rowsHtml;
}

async function blockUser(userId) {
  const reason = prompt('Enter block reason (10–500 characters):');
  if (!reason) {
    return;
  }
  await apiRequest(`/admin/users/${userId}/block`, { method: 'PUT', body: { reason } });
  await loadUsers();
  await loadAudit();
}

async function unblockUser(userId) {
  if (!confirm('Unblock this user?')) {
    return;
  }
  await apiRequest(`/admin/users/${userId}/block`, { method: 'DELETE' });
  await loadUsers();
  await loadAudit();
}

function renderAuditRow(entry) {
  const actor = entry.actorId || 'SYSTEM';
  const target = entry.targetUserId || entry.auctionId || '—';
  const reason = entry.reason || '—';

  return `
    <tr>
      <td><strong>${entry.action}</strong></td>
      <td style="font-size:12px;">${actor}</td>
      <td style="font-size:12px;">${target}</td>
      <td>${reason}</td>
      <td>${formatTime(entry.createdAt)}</td>
    </tr>
  `;
}

async function loadAudit() {
  const data = await apiRequest('/admin/audit');
  let rowsHtml = '';
  for (const entry of data.items) {
    rowsHtml += renderAuditRow(entry);
  }
  document.getElementById('admin-audit-body').innerHTML = rowsHtml;
}

function handleUsersTableClick(event) {
  const blockBtn = event.target.closest('.block-user-btn');
  if (blockBtn) {
    blockUser(blockBtn.dataset.id);
    return;
  }

  const unblockBtn = event.target.closest('.unblock-user-btn');
  if (unblockBtn) {
    unblockUser(unblockBtn.dataset.id);
  }
}

function setupPageEvents() {
  document.getElementById('admin-users-body').addEventListener('click', handleUsersTableClick);
}

async function startPage() {
  setupPageEvents();
  await initNavigation('admin');
  if (!currentUser || currentUser.role !== 'ADMIN') {
    window.location.href = '../index.html';
    return;
  }
  await loadUsers();
  await loadAudit();
}

startPage();
