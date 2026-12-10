const API_BASE = '/api/v1';

function generateUUID() {
  return crypto.randomUUID();
}

function buildRequestHeaders(options) {
  const headers = options.headers || {};
  const csrfToken = sessionStorage.getItem('csrfToken');
  const isMutation = options.method && options.method !== 'GET';

  if (csrfToken && isMutation) {
    headers['X-CSRF-Token'] = csrfToken;
  }

  const isJsonBody = options.body && !(options.body instanceof FormData);
  if (isJsonBody) {
    headers['Content-Type'] = 'application/json';
  }

  return headers;
}

async function apiRequest(path, options = {}) {
  const headers = buildRequestHeaders(options);
  let body = options.body;

  if (body && !(body instanceof FormData)) {
    body = JSON.stringify(body);
  }

  const fetchOptions = {
    ...options,
    headers,
    body,
    credentials: 'same-origin'
  };

  if (!options.method || options.method === 'GET') {
    fetchOptions.cache = 'no-store';
  }

  const response = await fetch(API_BASE + path, fetchOptions);

  if (response.status === 204) {
    return null;
  }

  const data = await response.json();
  if (!response.ok) {
    throw data.error || { code: 'UNKNOWN_ERROR', message: 'Request failed' };
  }

  return data;
}
