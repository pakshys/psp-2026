export function formatEur(cents) {
  if (cents === null || cents === undefined || Number.isNaN(Number(cents))) {
    return '—';
  }
  return new Intl.NumberFormat(undefined, {
    style: 'currency',
    currency: 'EUR'
  }).format(Number(cents) / 100);
}

export function centsToEurosText(cents) {
  if (typeof cents !== 'number') {
    return '';
  }
  return (cents / 100).toFixed(2);
}

export function parseEurosStringToCents(rawValue) {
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
