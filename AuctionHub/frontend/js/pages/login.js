import { apiRequest } from '../core/api.js';
import { bootPage } from '../core/page.js';
import { showNotice } from '../lib/dom.js';

let isRegisterMode = false;

function showLoginError(message) {
  showNotice('error-box', message, true);
}

function hideLoginError() {
  document.getElementById('error-box').classList.add('hidden');
}

function getReturnUrl() {
  const raw = new URLSearchParams(window.location.search).get('return');
  if (!raw) {
    return '/index.html';
  }

  try {
    const url = new URL(raw, window.location.href);
    if (url.origin === window.location.origin) {
      return url.pathname + url.search;
    }
  } catch (err) {
    // Fall through to default page
  }

  return '/index.html';
}

function applyAuthModeUi() {
  const nameGroup = document.getElementById('name-group');
  const nameInput = document.getElementById('displayName');
  const passwordInput = document.getElementById('password');
  const confirmGroup = document.getElementById('confirm-group');
  const confirmInput = document.getElementById('confirmPassword');

  if (isRegisterMode) {
    document.getElementById('form-title').textContent = 'Create Account';
    document.getElementById('submit-btn').textContent = 'Create Account';
    document.getElementById('toggle-mode-btn').textContent = 'Already have an account? Sign In';
    passwordInput.setAttribute('autocomplete', 'new-password');
    nameGroup.classList.remove('hidden');
    confirmGroup.classList.remove('hidden');
    nameInput.required = true;
    confirmInput.required = true;
    return;
  }

  document.getElementById('form-title').textContent = 'Sign In';
  document.getElementById('submit-btn').textContent = 'Sign In';
  document.getElementById('toggle-mode-btn').textContent = 'Need an account? Register';
  passwordInput.setAttribute('autocomplete', 'current-password');
  nameGroup.classList.add('hidden');
  confirmGroup.classList.add('hidden');
  nameInput.required = false;
  confirmInput.required = false;
}

function toggleAuthMode() {
  isRegisterMode = !isRegisterMode;
  hideLoginError();
  applyAuthModeUi();
}

async function handleAuthSubmit(event) {
  event.preventDefault();
  hideLoginError();

  const password = document.getElementById('password').value;
  const payload = {
    email: document.getElementById('email').value,
    password: password
  };

  if (isRegisterMode) {
    const confirmPassword = document.getElementById('confirmPassword').value;
    if (password !== confirmPassword) {
      showLoginError('Passwords do not match.');
      return;
    }
    payload.displayName = document.getElementById('displayName').value;
  }

  const endpoint = isRegisterMode ? '/auth/register' : '/auth/login';

  try {
    await apiRequest(endpoint, { method: 'POST', body: payload });
    window.location.href = getReturnUrl();
  } catch (err) {
    showLoginError(err?.message || 'Authentication failed');
  }
}

function setupPageEvents() {
  document.getElementById('toggle-mode-btn').addEventListener('click', toggleAuthMode);
  document.getElementById('auth-form').addEventListener('submit', handleAuthSubmit);
}

bootPage({ nav: 'login', setup: setupPageEvents });
