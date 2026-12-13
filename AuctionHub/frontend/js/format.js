function escapeHtml(value) {
  return String(value ?? '').replace(/[&<>"']/g, (c) => ({
    '&': '&amp;',
    '<': '&lt;',
    '>': '&gt;',
    '"': '&quot;',
    "'": '&#39;'
  }[c]));
}

function eurosToCents(inputId) {
  const el = document.getElementById(inputId);
  return parseEurosStringToCents(el ? el.value : '');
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
