let isRegisterMode = false;

function showError(message) {
  const errorBox = document.getElementById('error-box');
  errorBox.textContent = message;
  errorBox.classList.remove('hidden');
}

function hideError() {
  document.getElementById('error-box').classList.add('hidden');
}

function toggleAuthMode() {
  isRegisterMode = !isRegisterMode;
  hideError();

  const nameGroup = document.getElementById('name-group');
  const nameInput = document.getElementById('displayName');

  if (isRegisterMode) {
    document.getElementById('form-title').textContent = 'Create Account';
    document.getElementById('submit-btn').textContent = 'Create Account';
    document.getElementById('toggle-mode-btn').textContent = 'Already have an account? Sign In';
    nameGroup.classList.remove('hidden');
    nameInput.required = true;
  } else {
    document.getElementById('form-title').textContent = 'Sign In';
    document.getElementById('submit-btn').textContent = 'Sign In';
    document.getElementById('toggle-mode-btn').textContent = 'Need an account? Register';
    nameGroup.classList.add('hidden');
    nameInput.required = false;
  }
}

async function handleAuthSubmit(event) {
  event.preventDefault();
  hideError();

  const payload = {
    email: document.getElementById('email').value,
    password: document.getElementById('password').value
  };

  if (isRegisterMode) {
    payload.displayName = document.getElementById('displayName').value;
  }

  const endpoint = isRegisterMode ? '/auth/register' : '/auth/login';

  try {
    const data = await apiRequest(endpoint, { method: 'POST', body: payload });
    sessionStorage.setItem('csrfToken', data.csrfToken);
    window.location.href = '../index.html';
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
