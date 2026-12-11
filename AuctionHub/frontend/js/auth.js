let currentUser = null;

async function loadCurrentSession() {
  try {
    const sessionData = await apiRequest('/auth/session');
    currentUser = sessionData.user;
    sessionStorage.setItem('csrfToken', sessionData.csrfToken);
  } catch (err) {
    if (err?.status === 401 || err?.code === 'UNAUTHENTICATED' || err?.code === 'ACCOUNT_BLOCKED') {
      currentUser = null;
      sessionStorage.removeItem('csrfToken');
    }
  }
}

function buildNavLinks(activePage) {
  const items = [
    { page: 'browse', href: '/index.html', label: 'Browse' }
  ];

  if (currentUser) {
    items.push(
      { page: 'activity', href: '/pages/activity.html', label: 'My Activity' },
      { page: 'create', href: '/pages/create.html', label: 'New Auction' },
      { page: 'inbox', href: '/pages/inbox.html', label: 'Inbox <span id="nav-unread"></span>' },
      { page: 'account', href: '/pages/account.html', label: 'Account' }
    );

    if (currentUser.role === 'ADMIN') {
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

function buildRightNavSection(activePage) {
  if (!currentUser) {
    const activeClass = activePage === 'login' ? ' class="active"' : '';
    return `<a href="/pages/login.html"${activeClass}>Sign in / Register</a>`;
  }

  return `
    <span class="nav-user-label">${escapeHtml(currentUser.displayName)}</span>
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
  currentUser = null;
  sessionStorage.removeItem('csrfToken');
  window.location.href = '/index.html';
}

async function updateUnreadCount() {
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

async function initNavigation(activePage) {
  await loadCurrentSession();

  const nav = document.getElementById('navbar');
  if (!nav) {
    return;
  }

  nav.innerHTML = `
    <div>
      <span class="cds-brand">AUCTIONHUB</span>
      ${buildNavLinks(activePage)}
    </div>
    <div>${buildRightNavSection(activePage)}</div>
  `;

  if (currentUser) {
    document.getElementById('logout-btn').addEventListener('click', handleSignOut);
    await updateUnreadCount();
  }
}

async function requireLogin(activePage) {
  await initNavigation(activePage);
  if (!currentUser) {
    const back = window.location.pathname.split('/').pop() + window.location.search;
    window.location.href = '/pages/login.html?return=' + encodeURIComponent(back);
    return false;
  }
  return true;
}
