function escapeHtml(value) {
  return String(value ?? '').replace(/[&<>"']/g, (c) => ({
    '&': '&amp;',
    '<': '&lt;',
    '>': '&gt;',
    '"': '&quot;',
    "'": '&#39;'
  }[c]));
}

function formatEur(cents) {
  if (cents === null || cents === undefined || Number.isNaN(Number(cents))) {
    return '—';
  }
  return new Intl.NumberFormat(undefined, {
    style: 'currency',
    currency: 'EUR'
  }).format(Number(cents) / 100);
}

function formatTime(isoString) {
  if (!isoString) {
    return '—';
  }
  const date = new Date(isoString);
  if (Number.isNaN(date.getTime())) {
    return '—';
  }
  return date.toLocaleString([], {
    dateStyle: 'medium',
    timeStyle: 'short'
  });
}

function formatCountdown(targetIso, nowMs = Date.now()) {
  if (!targetIso) {
    return '—';
  }
  const targetMs = new Date(targetIso).getTime();
  if (Number.isNaN(targetMs) || Number.isNaN(nowMs)) {
    return '—';
  }

  const diffSeconds = Math.max(0, Math.floor((targetMs - nowMs) / 1000));
  const days = Math.floor(diffSeconds / 86400);
  const hours = Math.floor((diffSeconds % 86400) / 3600);
  const minutes = Math.floor((diffSeconds % 3600) / 60);
  const seconds = diffSeconds % 60;

  if (days > 0) {
    return `${days}d ${hours}h ${minutes}m`;
  }
  if (hours > 0) {
    return `${hours}h ${minutes}m ${seconds}s`;
  }
  return `${minutes}m ${seconds}s`;
}

function centsToEurosText(cents) {
  if (typeof cents !== 'number') {
    return '';
  }
  return (cents / 100).toFixed(2);
}

function parseEurosStringToCents(rawValue) {
  const trimmed = String(rawValue ?? '').trim();
  if (!trimmed) {
    return null;
  }
  const numberValue = Number(trimmed);
  if (!Number.isFinite(numberValue)) {
    return null;
  }
  return Math.round(numberValue * 100);
}

function eurosToCents(inputId) {
  const el = document.getElementById(inputId);
  return parseEurosStringToCents(el ? el.value : '');
}

function isoToLocalInput(isoString) {
  if (!isoString) {
    return '';
  }

  const date = new Date(isoString);
  if (Number.isNaN(date.getTime())) {
    return '';
  }

  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  const hours = String(date.getHours()).padStart(2, '0');
  const minutes = String(date.getMinutes()).padStart(2, '0');
  return `${year}-${month}-${day}T${hours}:${minutes}`;
}

function getImageItems(images) {
  if (!Array.isArray(images)) {
    return [];
  }

  const result = [];
  for (const item of images) {
    if (typeof item === 'string' && item.trim()) {
      result.push({ id: '', url: item.trim() });
    } else if (item && typeof item.url === 'string' && item.url.trim()) {
      result.push({ id: item.id || '', url: item.url.trim() });
    }
  }
  return result;
}

function showNotice(boxId, text, isError = false) {
  const box = document.getElementById(boxId);
  if (!box) {
    return;
  }
  box.textContent = text;
  box.className = 'notification-banner ' + (isError ? 'notification-error' : 'notification-success');
}

function capitalizeFirst(text) {
  const str = String(text || '');
  return str.charAt(0).toUpperCase() + str.slice(1);
}
