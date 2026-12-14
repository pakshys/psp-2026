import { apiRequest } from './api.js';
import { clearSession, getCurrentUser, loadCurrentSession } from './session.js';
import { escapeHtml } from '../lib/dom.js';
import { onRealtime } from './realtime.js';

function buildNavLinks(activePage, user) {
  const items = [
    { page: 'browse', href: '/index.html', label: 'Browse' }
  ];

  if (user) {
    items.push(
      { page: 'activity', href: '/pages/activity.html', label: 'My Activity' },
      { page: 'create', href: '/pages/create.html', label: 'New Auction' },
      { page: 'inbox', href: '/pages/inbox.html', label: 'Inbox <span id="nav-unread"></span>' },
      { page: 'account', href: '/pages/account.html', label: 'Account' }
    );

    if (user.role === 'ADMIN') {
      items.push({ page: 'admin', href: '/pages/admin.html', label: 'Administration' });
    }
  }

  return items
    .map((item) => {
      const activeClass = activePage === item.page ? ' class="active"' : '';
      return `<a href="${item.href}"${activeClass}>${item.label}</a>`;
    })
    .join('');
}

function buildRightNavSection(activePage, user) {
  if (!user) {
    const activeClass = activePage === 'login' ? ' class="active"' : '';
    return `<a href="/pages/login.html"${activeClass}>Sign in / Register</a>`;
  }

  return `
    <span class="nav-user-label">${escapeHtml(user.displayName)}</span>
    <a href="#" id="logout-btn">Sign out</a>
  `;
}

async function handleSignOut(event) {
  event.preventDefault();
  try {
    await apiRequest('/auth/session', { method: 'DELETE' });
  } catch (err) {
    // Continue sign-out redirect even if session already expired
  }
  clearSession();
  window.location.href = '/index.html';
}

export async function updateUnreadCount() {
  try {
    const data = await apiRequest('/notifications/unread-count');
    const badge = document.getElementById('nav-unread');
    if (badge) {
      badge.textContent = data.count > 0 ? `(${data.count})` : '';
    }
  } catch (err) {
    // Ignore when not signed in
  }
}

export async function initNavigation(activePage) {
  await loadCurrentSession();

  const nav = document.getElementById('navbar');
  if (!nav) {
    return;
  }

  const user = getCurrentUser();
  nav.innerHTML = `
    <div>
      <a href="/index.html" class="cds-brand">AUCTIONHUB</a>
      ${buildNavLinks(activePage, user)}
    </div>
    <div>${buildRightNavSection(activePage, user)}</div>
  `;

  if (user) {
    document.getElementById('logout-btn').addEventListener('click', handleSignOut);
    onRealtime('inbox.updated', updateUnreadCount);
    onRealtime('sync.required', updateUnreadCount);
    await updateUnreadCount();
  }
}

export async function requireLogin(activePage) {
  await initNavigation(activePage);
  if (!getCurrentUser()) {
    const back = window.location.pathname.split('/').pop() + window.location.search;
    window.location.href = '/pages/login.html?return=' + encodeURIComponent(back);
    return false;
  }
  return true;
}
