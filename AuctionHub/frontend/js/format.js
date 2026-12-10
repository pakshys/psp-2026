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
  return date.toLocaleString([], {
    dateStyle: 'medium',
    timeStyle: 'short'
  });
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
