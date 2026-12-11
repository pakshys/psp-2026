function showAdminMessage(text, isError = false) {
  showNotice('admin-msg', text, isError);
}

function renderUserRow(user) {
  const statusBadge = user.blockedAt
    ? '<span class="tag tag-cancelled">BLOCKED</span>'
    : '<span class="tag tag-active">ACTIVE</span>';

  let actionButton = '—';
  if (user.role !== 'ADMIN') {
    if (user.blockedAt) {
      actionButton = `<button type="button" class="btn btn-secondary unblock-user-btn" data-id="${escapeHtml(user.id)}">Unblock</button>`;
    } else {
      actionButton = `<button type="button" class="btn btn-danger block-user-btn" data-id="${escapeHtml(user.id)}">Block</button>`;
    }
  }

  return `
    <tr>
      <td>${escapeHtml(user.displayName)}</td>
      <td>${escapeHtml(user.email)}</td>
      <td>${escapeHtml(user.role)}</td>
      <td>${statusBadge}</td>
      <td>${actionButton}</td>
    </tr>
  `;
}

async function loadUsers() {
  try {
    const data = await apiRequest('/admin/users');
    document.getElementById('admin-users-body').innerHTML = (data.items || []).map(renderUserRow).join('');
  } catch (err) {
    showAdminMessage(err?.message || 'Could not load users.', true);
  }
}

async function blockUser(userId) {
  const reason = prompt('Enter block reason (10–500 characters):');
  if (!reason) {
    return;
  }
  try {
    await apiRequest(`/admin/users/${encodeURIComponent(userId)}/block`, { method: 'PUT', body: { reason } });
    showAdminMessage('User blocked.');
    await Promise.all([loadUsers(), loadAudit()]);
  } catch (err) {
    showAdminMessage(err?.message || 'Could not block user.', true);
  }
}

async function unblockUser(userId) {
  if (!confirm('Unblock this user?')) {
    return;
  }
  try {
    await apiRequest(`/admin/users/${encodeURIComponent(userId)}/block`, { method: 'DELETE' });
    showAdminMessage('User unblocked.');
    await Promise.all([loadUsers(), loadAudit()]);
  } catch (err) {
    showAdminMessage(err?.message || 'Could not unblock user.', true);
  }
}

function renderAuditRow(entry) {
  const actor = entry.actorId || 'SYSTEM';
  const target = entry.targetUserId || entry.auctionId || '—';
  const reason = entry.reason || '—';

  return `
    <tr>
      <td><strong>${escapeHtml(entry.action)}</strong></td>
      <td class="audit-id-cell">${escapeHtml(actor)}</td>
      <td class="audit-id-cell">${escapeHtml(target)}</td>
      <td>${escapeHtml(reason)}</td>
      <td>${escapeHtml(formatTime(entry.createdAt))}</td>
    </tr>
  `;
}

async function loadAudit() {
  try {
    const data = await apiRequest('/admin/audit');
    document.getElementById('admin-audit-body').innerHTML = (data.items || []).map(renderAuditRow).join('');
  } catch (err) {
    showAdminMessage(err?.message || 'Could not load audit trail.', true);
  }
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
  if (!(await requireLogin('admin'))) {
    return;
  }
  if (currentUser.role !== 'ADMIN') {
    window.location.href = '/index.html';
    return;
  }
  await Promise.all([loadUsers(), loadAudit()]);
}

startPage();
