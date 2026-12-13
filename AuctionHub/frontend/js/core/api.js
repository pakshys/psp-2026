export const API_BASE = '/api/v1';

export function generateUUID() {
  return crypto.randomUUID();
}

function buildRequestHeaders(options) {
  const headers = Object.assign({}, options.headers || {});
  const csrfToken = sessionStorage.getItem('csrfToken');
  const isMutation = options.method && options.method !== 'GET';

  if (csrfToken && isMutation) {
    headers['X-CSRF-Token'] = csrfToken;
  }

  const isJsonBody = options.body && !(options.body instanceof FormData);
  if (isJsonBody && !headers['Content-Type']) {
    headers['Content-Type'] = 'application/json';
  }

  return headers;
}

export async function apiRequest(path, options = {}) {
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

  let response;
  try {
    response = await fetch(API_BASE + path, fetchOptions);
  } catch (netErr) {
    const err = new Error(netErr?.message || 'Network request failed.');
    err.code = 'NETWORK_ERROR';
    err.status = 0;
    throw err;
  }

  if (response.status === 204) {
    return null;
  }

  let data = null;
  try {
    data = await response.json();
  } catch (parseErr) {
    data = null;
  }

  if (!response.ok) {
    const baseErr = data?.error || {
      code: 'HTTP_' + response.status,
      message: response.statusText || 'Request failed.'
    };
    const err = Object.assign(new Error(baseErr.message || 'Request failed.'), baseErr);
    err.status = response.status;
    err.fields = baseErr.details?.fields || null;
    throw err;
  }

  return data;
}
