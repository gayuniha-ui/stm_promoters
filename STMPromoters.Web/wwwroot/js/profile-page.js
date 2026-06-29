(async function () {
  const token = localStorage.getItem('stm_access_token');
  if (!token) {
    window.location.href = '/signin';
    return;
  }

  const headers = { Authorization: `Bearer ${token}` };
  const summary = document.getElementById('profileSummary');
  const details = document.getElementById('profileDetails');
  const watchlist = document.getElementById('watchlistItems');
  const myProperties = document.getElementById('myPropertiesItems');
  const agentAssignments = document.getElementById('agentAssignmentItems');
  const agentPanel = document.querySelector('[data-agent-profile-panel]');
  const agentLink = document.querySelector('[data-agent-profile-link]');
  setAgentSectionVisible(false);

  try {
    const profile = await fetchJson('/user/profile', headers);
    summary.innerHTML = `<strong>${escapeHtml(profile.name)}</strong><span>${escapeHtml(profile.email || '')}</span>`;
    details.innerHTML = `
      <div><strong>Name</strong><span>${escapeHtml(profile.name)}</span></div>
      <div><strong>Email</strong><span>${escapeHtml(profile.email)}</span></div>
      <div><strong>Mobile</strong><span>${escapeHtml(profile.mobileNumber || '-')}</span></div>
      <div><strong>Status</strong><span>${escapeHtml(profile.accountStatus)}</span></div>`;
  } catch (_) {
    window.location.href = '/signin';
    return;
  }

  try {
    const properties = await fetchJson('/properties/my', headers);
    myProperties.innerHTML = properties.length
      ? properties.map(renderMyPropertyCard).join('')
      : '<p>No submitted properties yet.</p>';
  } catch (_) {
    myProperties.innerHTML = '<p>Could not load your properties right now.</p>';
  }

  try {
    const agentData = await fetchJson('/user/agent-assignments', headers);
    const hasAgentRegistration = agentData.agentStatus && agentData.agentStatus !== 'Not registered';
    if (hasAgentRegistration) {
      setAgentSectionVisible(true);
      agentAssignments.innerHTML = renderAgentAssignments(agentData);
    } else {
      setAgentSectionVisible(false);
    }
  } catch (_) {
    setAgentSectionVisible(false);
  }

  try {
    const items = await fetchJson('/user/watchlist', headers);
    watchlist.innerHTML = items.length
      ? items.map(item => `<a class="watchlist-card" href="/properties/${escapeHtml(item.id)}"><strong>${escapeHtml(item.title)}</strong><span>${escapeHtml(item.location)} - ${escapeHtml(item.price)}</span></a>`).join('')
      : '<p>No saved properties yet.</p>';
  } catch (_) {
    watchlist.innerHTML = '<p>Could not load watchlist right now.</p>';
  }

  function renderAgentAssignments(data) {
    const assignments = Array.isArray(data.assignments) ? data.assignments : [];
    if (!assignments.length) {
      return `<p>Agent registration status: ${escapeHtml(data.agentStatus || '-')}. No properties are assigned to you yet.</p>`;
    }

    const agentMeta = `
      <div class="agent-assignment-summary">
        <span>Agent status: <strong>${escapeHtml(data.agentStatus || '-')}</strong></span>
        <span>Type: <strong>${escapeHtml(data.agentType || '-')}</strong></span>
        <span>Service area: <strong>${escapeHtml(data.serviceArea || '-')}</strong></span>
      </div>`;

    return agentMeta + assignments.map(renderAssignmentCard).join('');
  }

  function renderMyPropertyCard(item) {
    const status = String(item.status || 'Pending');
    const isPending = status.toLowerCase() === 'pending';
    const isRejected = status.toLowerCase() === 'rejected';
    const publicUrl = `/properties/${escapeHtml(item.id)}`;
    return `
      <article class="watchlist-card profile-property-card" id="property-${escapeHtml(item.id)}">
        <div class="profile-property-main">
          <div>
            <strong>${escapeHtml(item.title)}</strong>
            <span>${escapeHtml(item.location)} - ${escapeHtml(item.price)} (${escapeHtml(status)})</span>
          </div>
          ${status.toLowerCase() === 'approved'
            ? `<a class="profile-property-action" href="${publicUrl}">View property</a>`
            : `<button type="button" class="profile-property-action" data-property-toggle="${escapeHtml(item.id)}">View details</button>`}
        </div>
        ${isPending ? '<p class="profile-property-note">Your property is under admin review. It will be approved within 24 hours after verification.</p>' : ''}
        ${isRejected ? `<p class="profile-property-note profile-property-note-error">Rejected by admin: ${escapeHtml(item.reviewComment || 'Please update the listing details and contact STM Promoters for review.')}</p>` : ''}
        ${isRejected ? renderResubmitForm(item) : ''}
        <div class="profile-property-details" data-property-details="${escapeHtml(item.id)}" hidden>
          <span>Type: ${escapeHtml(item.adType || '-')} - ${escapeHtml(item.propertyType || '-')}</span>
          <span>Address: ${escapeHtml(item.address || item.location || '-')}</span>
          <span>Submitted: ${formatDate(item.createdAt)}</span>
          <p>${escapeHtml(item.description || '')}</p>
        </div>
      </article>`;
  }

  function renderResubmitForm(item) {
    return `
      <form class="profile-resubmit-form" data-resubmit-property="${escapeHtml(item.id)}">
        <div class="form-group">
          <label>Listing title</label>
          <input name="title" value="${escapeAttribute(item.title)}" required />
        </div>
        <div class="form-group">
          <label>Price</label>
          <input name="price" value="${escapeAttribute(item.price)}" required />
        </div>
        <div class="form-group">
          <label>Location</label>
          <input name="location" value="${escapeAttribute(item.location)}" required />
        </div>
        <div class="form-group">
          <label>Address / landmark</label>
          <input name="address" value="${escapeAttribute(item.address || '')}" />
        </div>
        <div class="form-group profile-resubmit-wide">
          <label>Description</label>
          <textarea name="description" required>${escapeHtml(item.description || '')}</textarea>
        </div>
        <div class="profile-resubmit-actions">
          <button type="submit" class="profile-property-action">Resubmit for review</button>
          <span class="profile-resubmit-message" role="status"></span>
        </div>
      </form>`;
  }

  function setAgentSectionVisible(visible) {
    if (agentPanel) agentPanel.hidden = !visible;
    if (agentLink) agentLink.hidden = !visible;
  }

  function renderAssignmentCard(item) {
    const statusClass = String(item.status || '').toLowerCase();
    return `
      <article class="agent-assignment-card">
        <div class="agent-assignment-head">
          <div>
            <strong>${escapeHtml(item.title)}</strong>
            <span>${escapeHtml(item.location)} - ${escapeHtml(item.price)} - ${escapeHtml(item.propertyType)}</span>
          </div>
          <span class="agent-status-pill ${escapeHtml(statusClass)}">${escapeHtml(item.status || 'Pending')}</span>
        </div>
        <div class="agent-assignment-meta">
          <span>Owner: ${escapeHtml(item.ownerName || '-')}</span>
          <span>Phone: ${escapeHtml(item.ownerPhone || '-')}</span>
          <span>Views: ${escapeHtml(item.viewCount ?? 0)}</span>
        </div>
        <div class="agent-journey">
          ${(Array.isArray(item.journey) ? item.journey : []).map(renderJourneyItem).join('')}
        </div>
      </article>`;
  }

  document.addEventListener('click', event => {
    const button = event.target.closest('[data-property-toggle]');
    if (!button) return;

    const id = button.dataset.propertyToggle;
    const details = document.querySelector(`[data-property-details="${cssEscape(id)}"]`);
    if (!details) return;

    details.hidden = !details.hidden;
    button.textContent = details.hidden ? 'View details' : 'Hide details';
  });

  document.addEventListener('submit', async event => {
    const form = event.target.closest('[data-resubmit-property]');
    if (!form) return;

    event.preventDefault();
    const id = form.dataset.resubmitProperty;
    const submit = form.querySelector('button[type="submit"]');
    const status = form.querySelector('.profile-resubmit-message');
    const payload = Object.fromEntries(new FormData(form).entries());

    if (submit) submit.disabled = true;
    if (status) {
      status.textContent = 'Submitting...';
      status.classList.remove('is-error', 'is-success');
    }

    try {
      const response = await fetch(`/properties/${encodeURIComponent(id)}`, {
        method: 'PUT',
        headers: { ...headers, 'Content-Type': 'application/json' },
        body: JSON.stringify(payload)
      });
      const text = await response.text();
      const data = text ? JSON.parse(text) : {};
      if (!response.ok) throw new Error(data.error || 'Unable to resubmit property.');

      if (status) {
        status.textContent = 'Resubmitted. Your property is now under admin review.';
        status.classList.add('is-success');
      }
      setTimeout(() => window.location.reload(), 900);
    } catch (error) {
      if (status) {
        status.textContent = error.message || 'Unable to resubmit property.';
        status.classList.add('is-error');
      }
      if (submit) submit.disabled = false;
    }
  });

  function renderJourneyItem(item) {
    const state = String(item.status || '').toLowerCase().replace(/\s+/g, '-');
    return `
      <div class="agent-journey-item ${escapeHtml(state)}">
        <span class="agent-journey-dot"></span>
        <div>
          <strong>${escapeHtml(item.label)}</strong>
          <small>${escapeHtml(item.status)}${item.at ? ` - ${formatDate(item.at)}` : ''}</small>
          <p>${escapeHtml(item.note || '')}</p>
        </div>
      </div>`;
  }

  async function fetchJson(url, requestHeaders) {
    const response = await fetch(url, { headers: requestHeaders });
    if (!response.ok) throw new Error('Request failed');
    return await response.json();
  }

  function formatDate(value) {
    const date = new Date(value);
    return Number.isNaN(date.getTime()) ? '' : date.toLocaleDateString(undefined, { day: '2-digit', month: 'short', year: 'numeric' });
  }

  function escapeHtml(value) {
    return String(value || '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
  }

  function escapeAttribute(value) {
    return escapeHtml(value).replace(/'/g, '&#39;');
  }

  function cssEscape(value) {
    return String(value || '').replace(/["\\]/g, '\\$&');
  }
})();
