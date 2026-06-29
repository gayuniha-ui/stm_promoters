(function () {
  const form = document.querySelector('[data-auth-form]');
  if (!form) return;

  const mode = form.dataset.authForm;
  const message = form.querySelector('.auth-message');
  const button = form.querySelector('.auth-submit');
  const resetPanel = form.querySelector('[data-reset-panel]');
  const resetStart = form.querySelector('[data-reset-start]');
  const resetFields = form.querySelector('[data-reset-fields]');
  const resetSend = form.querySelector('[data-reset-send]');
  const resetSubmit = form.querySelector('[data-reset-submit]');

  form.addEventListener('submit', async event => {
    event.preventDefault();
    if (!form.checkValidity()) {
      form.reportValidity();
      return;
    }

    const payload = Object.fromEntries(new FormData(form).entries());
    button.disabled = true;
    button.textContent = mode === 'signin' ? 'Signing in...' : 'Creating...';
    setMessage('', false);

    try {
      const response = await fetch(mode === 'signin' ? '/auth/login' : '/auth/signup', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(mode === 'signin'
          ? { email: payload.email, password: payload.password }
          : {
              name: payload.name,
              email: payload.email,
              mobileNumber: payload.mobileNumber,
              password: payload.password,
              confirmPassword: payload.confirmPassword
            })
      });
      const responseText = await response.text();
      const data = parseJson(responseText);
      if (!response.ok) {
        if (mode === 'signin' && data?.passwordResetAvailable) showResetPanel();
        throw new Error(extractError(data) || responseText.trim().slice(0, 220) || `Request failed with status ${response.status}.`);
      }

      saveSession(data);
      redirectAfterLogin();
    } catch (error) {
      setMessage(error.message || 'Something went wrong.', false);
    } finally {
      button.disabled = false;
      button.textContent = mode === 'signin' ? 'Sign In' : 'Create Account';
    }
  });

  resetStart?.addEventListener('click', () => {
    if (resetFields) resetFields.hidden = false;
  });

  resetSend?.addEventListener('click', async () => {
    const identifier = getIdentifier();
    if (!identifier) {
      setMessage('Enter your email or phone number first.', false);
      return;
    }

    await runResetAction(resetSend, 'Sending OTP...', '/auth/forgot-password', { email: identifier }, data => {
      if (resetFields) resetFields.hidden = false;
      setMessage(data.message || 'If the account exists, OTP will be sent.', true);
    });
  });

  resetSubmit?.addEventListener('click', async () => {
    const identifier = getIdentifier();
    const otp = form.querySelector('[name="resetOtp"]')?.value.trim() || '';
    const newPassword = form.querySelector('[name="newPassword"]')?.value || '';
    const confirmPassword = form.querySelector('[name="confirmPassword"]')?.value || '';
    if (!identifier || !otp || !newPassword || !confirmPassword) {
      setMessage('Enter email/phone, OTP, new password, and confirm password.', false);
      return;
    }

    await runResetAction(resetSubmit, 'Changing...', '/auth/reset-password', {
      email: identifier,
      otp,
      newPassword,
      confirmPassword
    }, data => {
      setMessage(data.message || 'Password changed successfully. Please sign in.', true);
      if (resetFields) resetFields.hidden = true;
      form.querySelector('[name="password"]').value = '';
    });
  });

  function saveSession(data) {
    localStorage.setItem('stm_access_token', data.accessToken || '');
    localStorage.setItem('stm_refresh_token', data.refreshToken || '');
    localStorage.setItem('stm_user', JSON.stringify(data.user || {}));
    setMessage(data.message || 'Success.', true);
  }

  function redirectAfterLogin() {
    const params = new URLSearchParams(window.location.search);
    const returnUrl = params.get('returnUrl');
    setTimeout(() => { window.location.href = returnUrl && returnUrl.startsWith('/') ? returnUrl : '/profile'; }, 600);
  }

  function showResetPanel() {
    if (resetPanel) resetPanel.hidden = false;
  }

  function getIdentifier() {
    return form.querySelector('[name="email"]')?.value.trim() || '';
  }

  async function runResetAction(actionButton, busyText, url, body, onSuccess) {
    const originalText = actionButton?.textContent || '';
    if (actionButton) {
      actionButton.disabled = true;
      actionButton.textContent = busyText;
    }
    setMessage('', false);

    try {
      const response = await fetch(url, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(body)
      });
      const responseText = await response.text();
      const data = parseJson(responseText);
      if (!response.ok) throw new Error(extractError(data) || responseText.trim().slice(0, 220) || `Request failed with status ${response.status}.`);
      onSuccess(data);
    } catch (error) {
      setMessage(error.message || 'Something went wrong.', false);
    } finally {
      if (actionButton) {
        actionButton.disabled = false;
        actionButton.textContent = originalText;
      }
    }
  }

  function setMessage(text, success) {
    if (!message) return;
    message.textContent = text;
    message.classList.toggle('auth-message-success', success);
    message.classList.toggle('auth-message-error', Boolean(text) && !success);
  }

  function extractError(data) {
    if (!data) return '';
    if (typeof data.error === 'string') return data.error;
    if (typeof data.title === 'string' && !data.errors) return data.title;
    if (data.errors && typeof data.errors === 'object') {
      return Object.values(data.errors)
        .flat()
        .filter(Boolean)
        .join(' ');
    }
    return '';
  }

  function parseJson(text) {
    if (!text) return {};
    try {
      return JSON.parse(text);
    } catch {
      return {};
    }
  }
})();
