import { apiRequest } from '../../core/api.js';
import { attempt, delegate, escapeHtml, withBusy } from '../../lib/dom.js';
import { formatTime } from '../../lib/datetime.js';
import { showAccountMessage } from './ui.js';

const PUSH_SUB_ID_KEY = 'auctionhub.pushSubscriptionId';

function isPushSupported() {
  return 'serviceWorker' in navigator && 'PushManager' in window;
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

async function getExistingPushSubscription() {
  if (!isPushSupported()) {
    return null;
  }
  const reg = await navigator.serviceWorker.getRegistration();
  if (!reg) {
    return null;
  }
  return reg.pushManager.getSubscription();
}

export async function refreshPushStatusText() {
  const statusEl = document.getElementById('push-status');
  if (!statusEl) {
    return;
  }

  if (!isPushSupported()) {
    statusEl.textContent = 'This browser: push not supported';
    return;
  }

  const sub = await getExistingPushSubscription();
  statusEl.textContent = sub ? 'This browser: push enabled' : 'This browser: push disabled';
}

function renderPushSubscriptionRow(item) {
  const status = item.disabledAt ? 'Disabled' : 'Active';
  return `
    <tr>
      <td>${escapeHtml(item.deviceLabel || 'Browser')}</td>
      <td>${escapeHtml(formatTime(item.createdAt))}</td>
      <td>${escapeHtml(status)}</td>
      <td><button type="button" class="btn btn-danger remove-sub-btn" data-id="${escapeHtml(item.id)}">Remove</button></td>
    </tr>
  `;
}

export async function loadPushSubscriptions() {
  const tbody = document.getElementById('push-subs-body');
  try {
    const data = await apiRequest('/push/subscriptions');
    const items = data.items || [];
    if (items.length === 0) {
      tbody.innerHTML = '<tr><td colspan="4">No push subscriptions registered.</td></tr>';
      return;
    }

    tbody.innerHTML = items.map(renderPushSubscriptionRow).join('');
  } catch (err) {
    tbody.innerHTML = `<tr><td colspan="4">${escapeHtml(err?.message || 'Could not load push subscriptions.')}</td></tr>`;
  }
}

function refreshPushPanel() {
  return Promise.all([refreshPushStatusText(), loadPushSubscriptions()]);
}

async function subscribeThisBrowser() {
  if (!isPushSupported()) {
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
}

async function unsubscribeThisBrowser() {
  const sub = await getExistingPushSubscription();
  if (sub) {
    const storedId = localStorage.getItem(PUSH_SUB_ID_KEY);
    if (storedId) {
      try {
        await apiRequest(`/push/subscriptions/${encodeURIComponent(storedId)}`, { method: 'DELETE' });
      } catch (err) {
        if (err.status !== 404) {
          throw err;
        }
      }
    }
    await sub.unsubscribe();
  }

  localStorage.removeItem(PUSH_SUB_ID_KEY);
  showAccountMessage('Push disabled on this browser.');
}

async function enablePush() {
  await withBusy(['enable-push-btn'], () =>
    attempt(subscribeThisBrowser, showAccountMessage, 'Could not enable push.')
  );
  await refreshPushPanel();
}

async function disablePush() {
  await withBusy(['disable-push-btn'], () =>
    attempt(unsubscribeThisBrowser, showAccountMessage, 'Could not disable push.')
  );
  await refreshPushPanel();
}

async function removeSubscription(id) {
  await attempt(async () => {
    await apiRequest(`/push/subscriptions/${encodeURIComponent(id)}`, { method: 'DELETE' });

    if (localStorage.getItem(PUSH_SUB_ID_KEY) === id) {
      const sub = await getExistingPushSubscription();
      if (sub) {
        await sub.unsubscribe();
      }
      localStorage.removeItem(PUSH_SUB_ID_KEY);
    }

    showAccountMessage('Subscription removed.');
  }, showAccountMessage, 'Could not remove subscription.');
  await refreshPushPanel();
}

export function setupPushEvents() {
  document.getElementById('enable-push-btn').addEventListener('click', enablePush);
  document.getElementById('disable-push-btn').addEventListener('click', disablePush);
  delegate('push-subs-body', '.remove-sub-btn', (btn) => removeSubscription(btn.dataset.id));
}

export { refreshPushPanel };
