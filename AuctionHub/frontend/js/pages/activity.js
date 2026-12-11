let currentScope = 'selling';

function updateScopeButtons(scope) {
  document.querySelectorAll('.scope-btn').forEach(btn => {
    btn.className = btn.dataset.scope === scope ? 'btn btn-primary scope-btn' : 'btn btn-tertiary scope-btn';
  });
}

function renderActivityRow(item) {
  const actionLink = item.state === 'DRAFT'
    ? `<a href="create.html?id=${item.id}" class="btn btn-secondary">Edit Draft</a>`
    : `<a href="auction.html?id=${item.id}" class="btn btn-primary">Open</a>`;

  return `
    <tr>
      <td>${item.title || '(Untitled Draft)'}</td>
      <td>${item.type}</td>
      <td><span class="tag tag-${item.state.toLowerCase()}">${item.state}</span></td>
      <td>${formatTime(item.endAt)}</td>
      <td>${actionLink}</td>
    </tr>
  `;
}

async function loadScope(scope) {
  currentScope = scope;
  updateScopeButtons(scope);

  const data = await apiRequest(`/me/auctions?scope=${scope}`);
  const tbody = document.getElementById('activity-body');

  if (data.items.length === 0) {
    tbody.innerHTML = '<tr><td colspan="5">No auctions in this list.</td></tr>';
    return;
  }

  tbody.innerHTML = data.items.map(renderActivityRow).join('');
}

function setupPageEvents() {
  document.querySelectorAll('.scope-btn').forEach(btn => {
    btn.addEventListener('click', () => loadScope(btn.dataset.scope));
  });
}

async function startPage() {
  setupPageEvents();
  await initNavigation('activity');
  if (!currentUser) {
    window.location.href = 'login.html?return=activity.html';
    return;
  }
  await loadScope(currentScope);
}

startPage();
