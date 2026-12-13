import { apiRequest } from './api.js';

let currentUser = null;

export function getCurrentUser() {
  return currentUser;
}

export function clearSession() {
  currentUser = null;
  sessionStorage.removeItem('csrfToken');
}

export async function loadCurrentSession() {
  try {
    const sessionData = await apiRequest('/auth/session');
    currentUser = sessionData.user;
    sessionStorage.setItem('csrfToken', sessionData.csrfToken);
  } catch (err) {
    if (err?.status === 401 || err?.code === 'UNAUTHENTICATED' || err?.code === 'ACCOUNT_BLOCKED') {
      clearSession();
    }
  }
}
