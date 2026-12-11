let currentUser = null;

function getRoute(target) {
  const inPagesFolder = window.location.pathname.includes('/pages/');

  if (target === 'index.html') {
    return inPagesFolder ? '../index.html' : 'index.html';
  }
  if (inPagesFolder) {
    return target;
  }
  return 'pages/' + target;
}

async function loadCurrentSession() {
  try {
    const sessionData = await apiRequest('/auth/session');
    currentUser = sessionData.user;
    sessionStorage.setItem('csrfToken', sessionData.csrfToken);
  } catch (err) {
    currentUser = null;
    sessionStorage.removeItem('csrfToken');
  }
}

function buildNavLinks(activePage) {
  let links = `<a href="${getRoute('index.html')}" class="${activePage === 'browse' ? 'active' : ''}">Browse</a>`;

  if (!currentUser) {
    return links;
  }

  links += `
    <a href="${getRoute('activity.html')}" class="${activePage === 'activity' ? 'active' : ''}">My Activity</a>
    <a href="${getRoute('create.html')}" class="${activePage === 'create' ? 'active' : ''}">New Auction</a>
    <a href="${getRoute('inbox.html')}" class="${activePage === 'inbox' ? 'active' : ''}">Inbox <span id="nav-unread"></span></a>
    <a href="${getRoute('account.html')}" class="${activePage === 'account' ? 'active' : ''}">Account</a>
  `;

  if (currentUser.role === 'ADMIN') {
    links += `<a href="${getRoute('admin.html')}" class="${activePage === 'admin' ? 'active' : ''}">Administration</a>`;
  }

  return links;
}

function buildRightNavSection(activePage) {
  if (!currentUser) {
    const activeClass = activePage === 'login' ? 'active' : '';
    return `<a href="${getRoute('login.html')}" class="${activeClass}">Sign in / Register</a>`;
  }

  return `
    <span style="margin-right:12px; font-size:12px;">${currentUser.displayName}</span>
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
  sessionStorage.removeItem('csrfToken');
  window.location.href = getRoute('index.html');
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

  const leftLinks = buildNavLinks(activePage);
  const rightLinks = buildRightNavSection(activePage);

  nav.innerHTML = `
    <div style="display:flex; align-items:center;">
      <span class="cds-brand">AUCTIONHUB</span>
      ${leftLinks}
    </div>
    <div style="display:flex; align-items:center;">${rightLinks}</div>
  `;

  if (currentUser) {
    document.getElementById('logout-btn').addEventListener('click', handleSignOut);
    await updateUnreadCount();
  }
}
