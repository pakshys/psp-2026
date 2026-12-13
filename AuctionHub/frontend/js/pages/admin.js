import { apiRequest } from '../core/api.js';
import { bootPage } from '../core/page.js';
import { attempt, delegate, escapeHtml, showNotice } from '../lib/dom.js';
import { formatTime } from '../lib/datetime.js';

function showAdminMessage(text, isError = false) {
  showNotice('admin-msg', text, isError);
}

function renderUserActionButton(user) {
  if (user.role === 'ADMIN') {
    return '—';
  }
  if (user.blockedAt) {
    return `<button type="button" class="btn btn-secondary unblock-user-btn" data-id="${escapeHtml(user.id)}">Unblock</button>`;
  }
  return `<button type="button" class="btn btn-danger block-user-btn" data-id="${escapeHtml(user.id)}">Block</button>`;
}

function renderUserRow(user) {
  const statusBadge = user.blockedAt
    ? '<span class="tag tag-cancelled">BLOCKED</span>'
    : '<span class="tag tag-active">ACTIVE</span>';

  return `
    <tr>
      <td>${escapeHtml(user.displayName)}</td>
      <td>${escapeHtml(user.email)}</td>
      <td>${escapeHtml(user.role)}</td>
      <td>${statusBadge}</td>
      <td>${renderUserActionButton(user)}</td>
    </tr>
  `;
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

function loadUsers() {
  return attempt(async () => {
    const data = await apiRequest('/admin/users');
    document.getElementById('admin-users-body').innerHTML = (data.items || []).map(renderUserRow).join('');
  }, showAdminMessage, 'Could not load users.');
}

function loadAudit() {
  return attempt(async () => {
    const data = await apiRequest('/admin/audit');
    document.getElementById('admin-audit-body').innerHTML = (data.items || []).map(renderAuditRow).join('');
  }, showAdminMessage, 'Could not load audit trail.');
}

async function blockUser(userId) {
  const reason = prompt('Enter block reason (10–500 characters):');
  if (!reason) {
    return;
  }

  await attempt(async () => {
    await apiRequest(`/admin/users/${encodeURIComponent(userId)}/block`, {
      method: 'PUT',
      body: { reason }
    });
    showAdminMessage('User blocked.');
    await Promise.all([loadUsers(), loadAudit()]);
  }, showAdminMessage, 'Could not block user.');
}

async function unblockUser(userId) {
  if (!confirm('Unblock this user?')) {
    return;
  }

  await attempt(async () => {
    await apiRequest(`/admin/users/${encodeURIComponent(userId)}/block`, { method: 'DELETE' });
    showAdminMessage('User unblocked.');
    await Promise.all([loadUsers(), loadAudit()]);
  }, showAdminMessage, 'Could not unblock user.');
}

function setupPageEvents() {
  delegate('admin-users-body', '.block-user-btn', (btn) => blockUser(btn.dataset.id));
  delegate('admin-users-body', '.unblock-user-btn', (btn) => unblockUser(btn.dataset.id));
}

bootPage({
  nav: 'admin',
  requireAuth: true,
  role: 'ADMIN',
  setup: setupPageEvents,
  init: () => Promise.all([loadUsers(), loadAudit()])
});
