let isRegisterMode = false;

function showError(message) {
  const errorBox = document.getElementById('error-box');
  errorBox.textContent = message;
  errorBox.classList.remove('hidden');
}

function hideError() {
  document.getElementById('error-box').classList.add('hidden');
}

function getReturnUrl() {
  const raw = new URLSearchParams(window.location.search).get('return');
  if (!raw || raw.startsWith('http') || raw.startsWith('//')) {
    return '../index.html';
  }
  return raw;
}

function toggleAuthMode() {
  isRegisterMode = !isRegisterMode;
  hideError();

  const nameGroup = document.getElementById('name-group');
  const nameInput = document.getElementById('displayName');
  const confirmGroup = document.getElementById('confirm-group');
  const confirmInput = document.getElementById('confirmPassword');

  if (isRegisterMode) {
    document.getElementById('form-title').textContent = 'Create Account';
    document.getElementById('submit-btn').textContent = 'Create Account';
    document.getElementById('toggle-mode-btn').textContent = 'Already have an account? Sign In';
    nameGroup.classList.remove('hidden');
    confirmGroup.classList.remove('hidden');
    nameInput.required = true;
    confirmInput.required = true;
  } else {
    document.getElementById('form-title').textContent = 'Sign In';
    document.getElementById('submit-btn').textContent = 'Sign In';
    document.getElementById('toggle-mode-btn').textContent = 'Need an account? Register';
    nameGroup.classList.add('hidden');
    confirmGroup.classList.add('hidden');
    nameInput.required = false;
    confirmInput.required = false;
  }
}

async function handleAuthSubmit(event) {
  event.preventDefault();
  hideError();

  const password = document.getElementById('password').value;
  const payload = {
    email: document.getElementById('email').value,
    password: password
  };

  if (isRegisterMode) {
    const confirmPassword = document.getElementById('confirmPassword').value;
    if (password !== confirmPassword) {
      showError('Passwords do not match.');
      return;
    }
    payload.displayName = document.getElementById('displayName').value;
  }

  const endpoint = isRegisterMode ? '/auth/register' : '/auth/login';

  try {
    const data = await apiRequest(endpoint, { method: 'POST', body: payload });
    sessionStorage.setItem('csrfToken', data.csrfToken);
    window.location.href = getReturnUrl();
  } catch (err) {
    showError(err.message || 'Authentication failed');
  }
}

function setupPageEvents() {
  document.getElementById('toggle-mode-btn').addEventListener('click', toggleAuthMode);
  document.getElementById('auth-form').addEventListener('submit', handleAuthSubmit);
}

async function startPage() {
  setupPageEvents();
  await initNavigation('login');
}

startPage();
