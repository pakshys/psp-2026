import { apiRequest } from '../core/api.js';
import { bootPage } from '../core/page.js';
import { escapeHtml } from '../lib/dom.js';
import { formatTime } from '../lib/datetime.js';

function updateScopeButtons(scope) {
  document.querySelectorAll('.scope-btn').forEach((btn) => {
    btn.className = btn.dataset.scope === scope ? 'btn btn-primary scope-btn' : 'btn btn-tertiary scope-btn';
  });
}

function renderActivityRow(item) {
  const safeId = encodeURIComponent(item.id);
  const stateLower = escapeHtml(String(item.state || '').toLowerCase());
  const actionLink = item.state === 'DRAFT'
    ? `<a href="/pages/create.html?id=${safeId}" class="btn btn-secondary">Edit Draft</a>`
    : `<a href="/pages/auction.html?id=${safeId}" class="btn btn-primary">Open</a>`;

  return `
    <tr>
      <td>${escapeHtml(item.title || '(Untitled Draft)')}</td>
      <td>${escapeHtml(item.type)}</td>
      <td><span class="tag tag-${stateLower}">${escapeHtml(item.state)}</span></td>
      <td>${escapeHtml(formatTime(item.endAt))}</td>
      <td>${actionLink}</td>
    </tr>
  `;
}

async function loadScope(scope) {
  updateScopeButtons(scope);
  const tbody = document.getElementById('activity-body');

  try {
    const data = await apiRequest(`/me/auctions?scope=${encodeURIComponent(scope)}`);
    if (!data.items || data.items.length === 0) {
      tbody.innerHTML = '<tr><td colspan="5">No auctions in this list.</td></tr>';
      return;
    }
    tbody.innerHTML = data.items.map(renderActivityRow).join('');
  } catch (err) {
    tbody.innerHTML = `<tr><td colspan="5">${escapeHtml(err?.message || 'Could not load activity.')}</td></tr>`;
  }
}

function setupPageEvents() {
  document.querySelectorAll('.scope-btn').forEach((btn) => {
    btn.addEventListener('click', () => loadScope(btn.dataset.scope));
  });
}

bootPage({
  nav: 'activity',
  requireAuth: true,
  setup: setupPageEvents,
  init: () => loadScope('selling')
});
