export function escapeHtml(value) {
  return String(value ?? '').replace(/[&<>"']/g, (c) => ({
    '&': '&amp;',
    '<': '&lt;',
    '>': '&gt;',
    '"': '&quot;',
    "'": '&#39;'
  }[c]));
}

export function capitalizeFirst(text) {
  const str = String(text || '');
  return str.charAt(0).toUpperCase() + str.slice(1);
}

export function showNotice(boxId, text, isError = false) {
  const box = document.getElementById(boxId);
  if (!box) {
    return;
  }
  box.textContent = text;
  box.className = 'notification-banner ' + (isError ? 'notification-error' : 'notification-success');
}

export function setButtonsDisabled(buttonIds, disabled) {
  for (const id of buttonIds) {
    const btn = document.getElementById(id);
    if (btn) {
      btn.disabled = disabled;
    }
  }
}

/* Disables the given buttons while `fn` runs. */
export async function withBusy(buttonIds, fn) {
  setButtonsDisabled(buttonIds, true);
  try {
    return await fn();
  } finally {
    setButtonsDisabled(buttonIds, false);
  }
}

/* Runs `fn` */
export async function attempt(fn, showError, fallbackMessage) {
  try {
    await fn();
    return true;
  } catch (err) {
    showError(err?.message || fallbackMessage, true);
    return false;
  }
}

/* Calls handler(matchedElement, event) when a click lands on an element matching */
export function delegate(root, selector, handler) {
  const rootEl = typeof root === 'string' ? document.getElementById(root) : root;
  if (!rootEl) {
    return;
  }
  rootEl.addEventListener('click', (event) => {
    const target = event.target.closest(selector);
    if (target && rootEl.contains(target)) {
      handler(target, event);
    }
  });
}
