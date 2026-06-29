(async function () {
  let currentUser = null;
  let currentAccessToken = '';

  renderAuth();
  await syncAuthState();
  renderAuth();

  document.addEventListener('click', () => {
    document.querySelectorAll('.account-menu.open').forEach(menu => menu.classList.remove('open'));
  });

  document.addEventListener('click', event => {
    const link = event.target.closest('a[href]');
    if (!link || link.target || event.defaultPrevented) return;

    const path = new URL(link.href, window.location.origin).pathname.toLowerCase();
    const protectedPaths = ['/post-free-property-ad', '/agent-registration', '/profile'];
    if (!protectedPaths.includes(path)) return;

    if (!localStorage.getItem('stm_access_token')) {
      event.preventDefault();
      window.location.href = `/signin?returnUrl=${encodeURIComponent(path)}`;
    }
  });

  async function syncAuthState() {
    currentAccessToken = localStorage.getItem('stm_access_token') || '';
    currentUser = readUser();

    if (!currentAccessToken) {
      currentAccessToken = await refreshAccessToken();
      currentUser = readUser();
    }

    if (!currentAccessToken) {
      clearStoredAuth();
      return;
    }

    try {
      const response = await fetch('/auth/me', {
        headers: { Authorization: `Bearer ${currentAccessToken}` }
      });

      if (response.ok) {
        currentUser = await response.json();
        localStorage.setItem('stm_user', JSON.stringify(currentUser));
        return;
      }
    } catch (_) {}

    currentAccessToken = await refreshAccessToken();
    currentUser = readUser();
    if (!currentAccessToken) clearStoredAuth();
  }

  function renderAuth() {
    const user = currentUser;
    const accessToken = currentAccessToken;

    document.querySelectorAll('.nav-container').forEach(container => {
      let account = container.querySelector('.header-account');
      if (!account) {
        account = document.createElement('div');
        account.className = 'header-account';
        const hamburger = container.querySelector('.hamburger');
        const languageToggle = container.querySelector('#langToggle');
        container.insertBefore(account, languageToggle || hamburger || null);
      }

      account.innerHTML = user && accessToken ? loggedInHtml(user) : loggedOutHtml();

      const toggle = account.querySelector('[data-account-toggle]');
      const menu = account.querySelector('.account-menu');
      if (toggle && menu) {
        toggle.addEventListener('click', event => {
          event.stopPropagation();
          menu.classList.toggle('open');
        });
      }

      const logoutButton = account.querySelector('[data-auth-logout]');
      if (logoutButton) logoutButton.addEventListener('click', logout);
    });
  }

  function loggedOutHtml() {
    return `
      <div class="header-auth-actions">
        <a href="/signin" class="header-auth-link">Sign In</a>
        <a href="/signup" class="header-auth-link header-auth-primary">Sign Up</a>
      </div>`;
  }

  function loggedInHtml(user) {
    const name = escapeHtml(user.name || 'My Account');
    return `
      <div class="account-dropdown">
        <button type="button" class="account-toggle" data-account-toggle>
          <i class="fas fa-user-circle"></i>
          <span>${name}</span>
          <i class="fas fa-chevron-down"></i>
        </button>
        <div class="account-menu">
          <a href="/profile"><i class="fas fa-table-columns"></i> Dashboard</a>
          <a href="/profile#my-properties"><i class="fas fa-house-user"></i> My Properties</a>
          <a href="/post-free-property-ad"><i class="fas fa-bullhorn"></i> Post New Property</a>
          <a href="/profile#watchlist"><i class="fas fa-heart"></i> Saved Properties</a>
          ${String(user.userType || '').toLowerCase() === 'agent' ? '<a href="/agents/me"><i class="fas fa-user-tie"></i> Agent Dashboard</a>' : ''}
          <button type="button" data-auth-logout><i class="fas fa-right-from-bracket"></i> Logout</button>
        </div>
      </div>`;
  }

  async function refreshAccessToken() {
    const refreshToken = localStorage.getItem('stm_refresh_token');
    if (!refreshToken) return '';

    try {
      const response = await fetch('/auth/refresh-token', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ refreshToken })
      });
      if (!response.ok) return '';

      const data = await response.json();
      const accessToken = data.accessToken || '';
      if (!accessToken) return '';

      localStorage.setItem('stm_access_token', accessToken);
      localStorage.setItem('stm_refresh_token', data.refreshToken || refreshToken);
      if (data.user) localStorage.setItem('stm_user', JSON.stringify(data.user));
      return accessToken;
    } catch (_) {
      return '';
    }
  }

  async function logout() {
    const refreshToken = localStorage.getItem('stm_refresh_token');
    try {
      if (refreshToken) {
        await fetch('/auth/logout', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ refreshToken })
        });
      }
    } catch (_) {}

    clearStoredAuth();
    window.location.href = '/signin';
  }

  function clearStoredAuth() {
    currentUser = null;
    currentAccessToken = '';
    localStorage.removeItem('stm_access_token');
    localStorage.removeItem('stm_refresh_token');
    localStorage.removeItem('stm_user');
  }

  function readUser() {
    try {
      const raw = localStorage.getItem('stm_user');
      return raw ? JSON.parse(raw) : null;
    } catch (_) {
      return null;
    }
  }

  function escapeHtml(value) {
    return String(value || '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
  }
})();
