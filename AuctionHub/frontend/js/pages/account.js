const PUSH_SUB_ID_KEY = 'auctionhub.pushSubscriptionId';
function showAccountMessage(text, isError = false) {
  showNotice('account-msg', text, isError);
}

function renderProfile() {
  const box = document.getElementById('profile-box');
  if (!currentUser) {
    return;
  }
  box.innerHTML = `
    <h2>Profile</h2>
    <p><strong>Display Name:</strong> ${escapeHtml(currentUser.displayName)}</p>
    <p><strong>Email:</strong> ${escapeHtml(currentUser.email)}</p>
  `;
}

function urlBase64ToUint8Array(base64String) {
  const padding = '='.repeat((4 - (base64String.length % 4)) % 4);
  const base64 = (base64String + padding).replace(/-/g, '+').replace(/_/g, '/');
  const rawData = window.atob(base64);
  const outputArray = new Uint8Array(rawData.length);
  for (let i = 0; i < rawData.length; i++) {
    outputArray[i] = rawData.charCodeAt(i);
  }
  return outputArray;
}

async function refreshPushStatusText() {
  const statusEl = document.getElementById('push-status');
  if (!('serviceWorker' in navigator) || !('PushManager' in window)) {
    statusEl.textContent = 'This browser: push not supported';
    return;
  }
  const reg = await navigator.serviceWorker.getRegistration();
  const sub = reg ? await reg.pushManager.getSubscription() : null;
  statusEl.textContent = sub ? 'This browser: push enabled' : 'This browser: push disabled';
}

async function enablePush() {
  const btn = document.getElementById('enable-push-btn');
  btn.disabled = true;
  try {
    if (!('serviceWorker' in navigator) || !('PushManager' in window)) {
      showAccountMessage('Web Push is not supported in this browser.', true);
      return;
    }
    const permission = await Notification.requestPermission();
    if (permission !== 'granted') {
      showAccountMessage('Push permission was not granted.', true);
      return;
    }

    const reg = await navigator.serviceWorker.register('/sw.js');

    let sub = await reg.pushManager.getSubscription();
    if (!sub) {
      const keyData = await apiRequest('/push/public-key');
      sub = await reg.pushManager.subscribe({
        userVisibleOnly: true,
        applicationServerKey: urlBase64ToUint8Array(keyData.publicKey)
      });
    }

    const subJson = sub.toJSON();
    const saved = await apiRequest('/push/subscriptions', {
      method: 'POST',
      body: {
        endpoint: subJson.endpoint,
        keys: {
          p256dh: subJson.keys?.p256dh || '',
          auth: subJson.keys?.auth || ''
        },
        deviceLabel: navigator.userAgent.slice(0, 60)
      }
    });
    localStorage.setItem(PUSH_SUB_ID_KEY, saved.id);

    showAccountMessage('Push enabled on this browser.');
  } catch (err) {
    showAccountMessage(err?.message || 'Could not enable push.', true);
  } finally {
    btn.disabled = false;
    await Promise.all([refreshPushStatusText(), loadPushSubscriptions()]);
  }
}

async function disablePush() {
  const btn = document.getElementById('disable-push-btn');
  btn.disabled = true;
  try {
    if ('serviceWorker' in navigator && 'PushManager' in window) {
      const reg = await navigator.serviceWorker.getRegistration();
      const sub = reg ? await reg.pushManager.getSubscription() : null;
      if (sub) {
        const storedId = localStorage.getItem(PUSH_SUB_ID_KEY);
        if (storedId) {
          try {
            await apiRequest(`/push/subscriptions/${encodeURIComponent(storedId)}`, { method: 'DELETE' });
          } catch (err) {
            if (err.status !== 404) throw err;
          }
        }
        await sub.unsubscribe();
      }
    }
    localStorage.removeItem(PUSH_SUB_ID_KEY);
    showAccountMessage('Push disabled on this browser.');
  } catch (err) {
    showAccountMessage(err?.message || 'Could not disable push.', true);
  } finally {
    btn.disabled = false;
    await Promise.all([refreshPushStatusText(), loadPushSubscriptions()]);
  }
}

async function loadPushSubscriptions() {
  const tbody = document.getElementById('push-subs-body');
  try {
    const data = await apiRequest('/push/subscriptions');
    const items = data.items || [];
    if (items.length === 0) {
      tbody.innerHTML = '<tr><td colspan="4">No push subscriptions registered.</td></tr>';
      return;
    }

    tbody.innerHTML = items
      .map((item) => {
        const status = item.disabledAt ? 'Disabled' : 'Active';
        return `
          <tr>
            <td>${escapeHtml(item.deviceLabel || 'Browser')}</td>
            <td>${escapeHtml(formatTime(item.createdAt))}</td>
            <td>${escapeHtml(status)}</td>
            <td><button type="button" class="btn btn-danger remove-sub-btn" data-id="${escapeHtml(item.id)}">Remove</button></td>
          </tr>
        `;
      })
      .join('');
  } catch (err) {
    tbody.innerHTML = `<tr><td colspan="4">${escapeHtml(err?.message || 'Could not load push subscriptions.')}</td></tr>`;
  }
}

async function removeSubscription(id) {
  try {
    await apiRequest(`/push/subscriptions/${encodeURIComponent(id)}`, { method: 'DELETE' });

    if (localStorage.getItem(PUSH_SUB_ID_KEY) === id) {
      const reg = await navigator.serviceWorker?.getRegistration();
      const sub = reg ? await reg.pushManager.getSubscription() : null;
      if (sub) await sub.unsubscribe();
      localStorage.removeItem(PUSH_SUB_ID_KEY);
    }

    showAccountMessage('Subscription removed.');
  } catch (err) {
    showAccountMessage(err?.message || 'Could not remove subscription.', true);
  } finally {
    await Promise.all([loadPushSubscriptions(), refreshPushStatusText()]);
  }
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

    tbody.innerHTML = items
      .map((session) => {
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
      })
      .join('');
  } catch (err) {
    tbody.innerHTML = `<tr><td colspan="3">${escapeHtml(err?.message || 'Could not load sessions.')}</td></tr>`;
  }
}

async function revokeSession(id) {
  if (!confirm('Revoke this device session?')) {
    return;
  }
  try {
    await apiRequest(`/sessions/${encodeURIComponent(id)}`, { method: 'DELETE' });
    showAccountMessage('Session revoked.');
    await loadSessions();
  } catch (err) {
    showAccountMessage(err?.message || 'Could not revoke session.', true);
  }
}

function setupPageEvents() {
  document.getElementById('enable-push-btn').addEventListener('click', enablePush);
  document.getElementById('disable-push-btn').addEventListener('click', disablePush);

  document.getElementById('push-subs-body').addEventListener('click', (event) => {
    const btn = event.target.closest('.remove-sub-btn');
    if (btn) {
      removeSubscription(btn.dataset.id);
    }
  });

  document.getElementById('account-sessions-body').addEventListener('click', (event) => {
    const btn = event.target.closest('.revoke-session-btn');
    if (btn) {
      revokeSession(btn.dataset.id);
    }
  });
}

async function startPage() {
  setupPageEvents();
  if (!(await requireLogin('account'))) {
    return;
  }
  renderProfile();
  await Promise.all([refreshPushStatusText(), loadPushSubscriptions(), loadSessions()]);
}

startPage();
