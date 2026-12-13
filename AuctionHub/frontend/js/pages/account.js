import { apiRequest } from '../core/api.js';
import { bootPage } from '../core/page.js';
import { getCurrentUser } from '../core/session.js';
import { attempt, delegate, escapeHtml } from '../lib/dom.js';
import { formatTime } from '../lib/datetime.js';
import { showAccountMessage } from './account/ui.js';
import { refreshPushPanel, setupPushEvents } from './account/push.js';

function renderProfile() {
  const user = getCurrentUser();
  const box = document.getElementById('profile-box');
  if (!user || !box) {
    return;
  }

  box.innerHTML = `
    <h2>Profile</h2>
    <p><strong>Display Name:</strong> ${escapeHtml(user.displayName)}</p>
    <p><strong>Email:</strong> ${escapeHtml(user.email)}</p>
  `;
}

function renderSessionRow(session) {
  const currentLabel = session.isCurrent ? '<strong>(Current)</strong>' : '';
  const actionCell = session.isCurrent
    ? 'Active'
    : `<button type="button" class="btn btn-danger revoke-session-btn" data-id="${escapeHtml(session.id)}">Revoke</button>`;

  return `
    <tr>
      <td>${escapeHtml(session.deviceLabel)} ${currentLabel}</td>
      <td>${escapeHtml(formatTime(session.createdAt))}</td>
      <td>${actionCell}</td>
    </tr>
  `;
}

async function loadSessions() {
  const tbody = document.getElementById('account-sessions-body');
  try {
    const data = await apiRequest('/sessions');
    const items = data.items || [];
    if (items.length === 0) {
      tbody.innerHTML = '<tr><td colspan="3">No active sessions found.</td></tr>';
      return;
    }

    tbody.innerHTML = items.map(renderSessionRow).join('');
  } catch (err) {
    tbody.innerHTML = `<tr><td colspan="3">${escapeHtml(err?.message || 'Could not load sessions.')}</td></tr>`;
  }
}

async function revokeSession(id) {
  if (!confirm('Revoke this device session?')) {
    return;
  }

  await attempt(async () => {
    await apiRequest(`/sessions/${encodeURIComponent(id)}`, { method: 'DELETE' });
    showAccountMessage('Session revoked.');
    await loadSessions();
  }, showAccountMessage, 'Could not revoke session.');
}

function setupPageEvents() {
  setupPushEvents();
  delegate('account-sessions-body', '.revoke-session-btn', (btn) => revokeSession(btn.dataset.id));
}

bootPage({
  nav: 'account',
  requireAuth: true,
  setup: setupPageEvents,
  init: async () => {
    renderProfile();
    await Promise.all([refreshPushPanel(), loadSessions()]);
  }
});
