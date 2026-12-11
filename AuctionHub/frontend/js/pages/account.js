function showAccountMessage(text, isError = false) {
  const box = document.getElementById('account-msg');
  box.textContent = text;
  box.className = isError ? 'notification-banner notification-error' : 'notification-banner notification-success';
}

function renderProfile() {
  const box = document.getElementById('profile-box');
  if (!currentUser) {
    return;
  }
  box.innerHTML = `
    <h2>Profile</h2>
    <p><strong>Display Name:</strong> ${currentUser.displayName}</p>
    <p><strong>Email:</strong> ${currentUser.email}</p>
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

function arrayBufferToBase64Url(buffer) {
  if (!buffer) {
    return '';
  }
  const bytes = new Uint8Array(buffer);
  let binary = '';
  for (let i = 0; i < bytes.byteLength; i++) {
    binary += String.fromCharCode(bytes[i]);
  }
  return window.btoa(binary).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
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
  try {
    if (!('serviceWorker' in navigator) || !('PushManager' in window)) {
      showAccountMessage('Web Push is not supported in this browser.', true);
      return;
    }
    const permission = await Notification.requestPermission();
    if (permission !== 'granted') {
      showAccountMessage('Push permission was not granted.', true);
      await refreshPushStatusText();
      return;
    }

    const keyData = await apiRequest('/push/public-key');
    const reg = await navigator.serviceWorker.register('../sw.js');
    const sub = await reg.pushManager.subscribe({
      userVisibleOnly: true,
      applicationServerKey: urlBase64ToUint8Array(keyData.publicKey)
    });

    const subJson = sub.toJSON();
    await apiRequest('/push/subscriptions', {
      method: 'POST',
      body: {
        endpoint: subJson.endpoint,
        keys: {
          p256dh: subJson.keys ? subJson.keys.p256dh : arrayBufferToBase64Url(sub.getKey('p256dh')),
          auth: subJson.keys ? subJson.keys.auth : arrayBufferToBase64Url(sub.getKey('auth'))
        },
        deviceLabel: navigator.userAgent.slice(0, 60)
      }
    });

    showAccountMessage('Push enabled on this browser.');
    await refreshPushStatusText();
    await loadPushSubscriptions();
  } catch (err) {
    showAccountMessage(err.message || 'Could not enable push.', true);
  }
}

async function disablePush() {
  try {
    if ('serviceWorker' in navigator && 'PushManager' in window) {
      const reg = await navigator.serviceWorker.getRegistration();
      const sub = reg ? await reg.pushManager.getSubscription() : null;
      if (sub) {
        const listData = await apiRequest('/push/subscriptions');
        for (const item of listData.items || []) {
          if (item.endpoint === sub.endpoint) {
            await apiRequest(`/push/subscriptions/${item.id}`, { method: 'DELETE' });
          }
        }
        await sub.unsubscribe();
      }
    }
    showAccountMessage('Push disabled on this browser.');
    await refreshPushStatusText();
    await loadPushSubscriptions();
  } catch (err) {
    showAccountMessage(err.message || 'Could not disable push.', true);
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

    let html = '';
    for (const item of items) {
      const status = item.disabledAt ? 'Disabled' : 'Active';
      html += `
        <tr>
          <td>${item.deviceLabel || 'Browser'}</td>
          <td>${formatTime(item.createdAt)}</td>
          <td>${status}</td>
          <td><button class="btn btn-danger remove-sub-btn" data-id="${item.id}">Remove</button></td>
        </tr>
      `;
    }
    tbody.innerHTML = html;
  } catch (err) {
    tbody.innerHTML = '<tr><td colspan="4">Could not load push subscriptions.</td></tr>';
  }
}

async function removeSubscription(id) {
  await apiRequest(`/push/subscriptions/${id}`, { method: 'DELETE' });
  await loadPushSubscriptions();
  await refreshPushStatusText();
}

async function loadSessions() {
  const tbody = document.getElementById('account-sessions-body');
  const data = await apiRequest('/sessions');
  const items = data.items || [];

  let html = '';
  for (const session of items) {
    const currentLabel = session.isCurrent ? '<strong>(Current)</strong>' : '';
    const actionCell = session.isCurrent
      ? 'Active'
      : `<button class="btn btn-danger revoke-session-btn" data-id="${session.id}">Revoke</button>`;

    html += `
      <tr>
        <td>${session.deviceLabel} ${currentLabel}</td>
        <td>${formatTime(session.createdAt)}</td>
        <td>${actionCell}</td>
      </tr>
    `;
  }
  tbody.innerHTML = html;
}

async function revokeSession(id) {
  if (!confirm('Revoke this device session?')) {
    return;
  }
  await apiRequest(`/sessions/${id}`, { method: 'DELETE' });
  await loadSessions();
}

function setupPageEvents() {
  document.getElementById('enable-push-btn').addEventListener('click', enablePush);
  document.getElementById('disable-push-btn').addEventListener('click', disablePush);

  document.getElementById('push-subs-body').addEventListener('click', event => {
    const btn = event.target.closest('.remove-sub-btn');
    if (btn) {
      removeSubscription(btn.dataset.id);
    }
  });

  document.getElementById('account-sessions-body').addEventListener('click', event => {
    const btn = event.target.closest('.revoke-session-btn');
    if (btn) {
      revokeSession(btn.dataset.id);
    }
  });
}

async function startPage() {
  setupPageEvents();
  await initNavigation('account');
  if (!currentUser) {
    window.location.href = 'login.html?return=account.html';
    return;
  }
  renderProfile();
  await refreshPushStatusText();
  await loadPushSubscriptions();
  await loadSessions();
}

startPage();
