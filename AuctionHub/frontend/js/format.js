function formatEur(cents) {
  if (cents === null || cents === undefined) {
    return '—';
  }
  const euros = (cents / 100).toFixed(2);
  return '€' + euros;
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

function formatCountdown(targetIso, nowIso) {
  if (!targetIso) {
    return '—';
  }
  const targetMs = new Date(targetIso).getTime();
  const baseMs = nowIso ? new Date(nowIso).getTime() : Date.now();
  if (Number.isNaN(targetMs) || Number.isNaN(baseMs)) {
    return '—';
  }

  const diffSeconds = Math.max(0, Math.floor((targetMs - baseMs) / 1000));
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

function eurosToCents(inputId) {
  const rawValue = document.getElementById(inputId).value;
  const numberValue = parseFloat(rawValue || 0);
  return Math.round(numberValue * 100);
}

function padTwoDigits(num) {
  if (num < 10) {
    return '0' + num;
  }
  return String(num);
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
  const month = padTwoDigits(date.getMonth() + 1);
  const day = padTwoDigits(date.getDate());
  const hours = padTwoDigits(date.getHours());
  const minutes = padTwoDigits(date.getMinutes());
  return year + '-' + month + '-' + day + 'T' + hours + ':' + minutes;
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
