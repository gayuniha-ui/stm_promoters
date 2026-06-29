(function(){
  const API = '/api';
  const gridId = 'propGrid';
  const homePageLimit = Math.min(Math.max(Number(window.stmHomePagePropertyLimit) || 6, 1), 100);
  let accessToken = localStorage.getItem('stm_access_token') || '';
  let allProps = [];
  let compareList = [];
  let savedPropertyIds = new Set();
  const demoProperties = [
    { id: 1, title: 'DTCP Plot near Prozone Mall', location: 'Saravanampatty', price: 1500000, price_unit: 'cent', area: 5.5, area_unit: 'cents', bedrooms: null, type: 'Residential Plot', transaction: 'Sell', is_dtcp: true, approved: 'DTCP', facing: 'North', badge: 'Sale', description: 'Premium DTCP-approved plot close to Prozone Mall and major amenities.', views: 420, amenities: ['Corner Plot','Near Hospital'], agent_name: 'Arun', agent_phone: '+91 94428 68876' },
    { id: 2, title: 'Luxury Villa near Ganapathy', location: 'Ganapathy', price: 8500000, price_unit: 'total', area: 2200, area_unit: 'sqft', bedrooms: 4, type: 'Villa', transaction: 'Sell', is_cmda: true, approved: 'CMDA', facing: 'East', badge: 'Sale', description: 'Spacious 4 BHK villa with landscaped garden and premium finishes.', views: 312, amenities: ['Gated Community','Swimming Pool'], agent_name: 'Kavitha', agent_phone: '+91 98765 43210' },
    { id: 3, title: '3 BHK Apartment in Peelamedu', location: 'Peelamedu', price: 6200000, price_unit: 'total', area: 1450, area_unit: 'sqft', bedrooms: 3, type: 'Apartment', transaction: 'Buy', is_dtcp: false, approved: 'CMDA', facing: 'South', badge: 'Buy', description: 'Modern apartment in a well-connected neighborhood near IT parks.', views: 270, amenities: ['Near School','Near IT Park'], agent_name: 'Priya', agent_phone: '+91 93658 12345' },
    { id: 4, title: 'Commercial Space at RS Puram', location: 'RS Puram', price: 18000000, price_unit: 'total', area: 3200, area_unit: 'sqft', bedrooms: null, type: 'Commercial Space', transaction: 'Sell', is_dtcp: false, approved: 'Panchayat', facing: 'West', badge: 'Commercial', description: 'Prime commercial property in the heart of RS Puram with strong foot traffic.', views: 188, amenities: ['Near Hospital','Near School'], agent_name: 'Ramesh', agent_phone: '+91 94420 11223' },
    { id: 5, title: 'Agricultural Land in Sulur', location: 'Sulur', price: 2700000, price_unit: 'acre', area: 2.5, area_unit: 'acres', bedrooms: null, type: 'Agricultural Land', transaction: 'Sell', is_dtcp: false, approved: 'Panchayat', facing: 'East', badge: 'Land', description: 'Fertile agricultural land ideal for farming or long term investment.', views: 146, amenities: ['Near Road'], agent_name: 'Sharma', agent_phone: '+91 94422 33445' },
    { id: 6, title: 'Rent 2 BHK House in Singanallur', location: 'Singanallur', price: 24000, price_unit: 'per_month', area: 1000, area_unit: 'sqft', bedrooms: 2, type: 'House', transaction: 'Rent', is_dtcp: false, approved: 'DTCP', facing: 'North', badge: 'Rent', description: 'Comfortable 2 BHK house available on rent in a peaceful residential street.', views: 98, amenities: ['Near School'], agent_name: 'Meera', agent_phone: '+91 96789 55443' }
  ];

  window.applyFilters = function() {
    const txChecked = [...document.querySelectorAll('.checkbox-group input[value=buy]:checked, .checkbox-group input[value=rent]:checked')].map(i => i.value);
    const typeChecked = [...document.querySelectorAll('#typeFilters input:checked')].map(i => i.value);
    const locChecked = [...document.querySelectorAll('#locFilters input:checked')].map(i => i.value);
    const bedroomChecked = [...document.querySelectorAll('.checkbox-group input[value="2"]:checked, .checkbox-group input[value="3"]:checked, .checkbox-group input[value="4"]:checked')].map(i => i.value);
    const approvedChecked = [...document.querySelectorAll('.checkbox-group input[value="DTCP"]:checked, .checkbox-group input[value="CMDA"]:checked, .checkbox-group input[value="Panchayat"]:checked')].map(i => i.value);
    const facingChecked = [...document.querySelectorAll('.checkbox-group input[value="North"]:checked, .checkbox-group input[value="South"]:checked, .checkbox-group input[value="East"]:checked, .checkbox-group input[value="West"]:checked')].map(i => i.value);
    const minP = document.getElementById('minPrice')?.value;
    const maxP = document.getElementById('maxPrice')?.value;

    const filters = {};
    if (txChecked.length === 1) filters.transaction = txChecked[0];
    if (typeChecked.length === 1) filters.type = typeChecked[0];
    if (locChecked.length === 1) filters.location = locChecked[0];
    if (bedroomChecked.length === 1) filters.bedrooms = Number(bedroomChecked[0]);
    if (approvedChecked.length === 1) filters.approved = approvedChecked[0];
    if (facingChecked.length === 1) filters.facing = facingChecked[0];
    if (minP) filters.min_price = Number(minP) * 100000;
    if (maxP) filters.max_price = Number(maxP) * 100000;

    const banner = document.getElementById('aiResultBanner');
    if (banner) banner.style.display = 'none';
    loadProperties(filters, 1);
  };

  window.clearFilters = function() {
    document.querySelectorAll('.filter-sidebar input[type=checkbox]').forEach(i => i.checked = false);
    document.getElementById('minPrice').value = '';
    document.getElementById('maxPrice').value = '';
    document.getElementById('sideAiInput').value = '';
    const banner = document.getElementById('aiResultBanner');
    if (banner) banner.style.display = 'none';
    loadProperties({}, 1);
  };

  window.showMainTab = function(tab, btn) {
    document.querySelectorAll('.main-tab').forEach(el => el.classList.remove('active'));
    document.querySelectorAll('.tab-content').forEach(el => el.classList.remove('active'));
    if (btn) btn.classList.add('active');
    document.getElementById('tab-' + tab)?.classList.add('active');
  };

  async function loadProperties(filters = {}, page = 1) {
    const grid = document.getElementById(gridId);
    if (!grid) return;
    showSkeletons();

    let url = `${API}/properties?page=${page}&limit=${homePageLimit}`;
    if (filters.type) url += `&type=${encodeURIComponent(filters.type)}`;
    if (filters.location) url += `&location=${encodeURIComponent(filters.location)}`;
    if (filters.transaction) url += `&transaction=${encodeURIComponent(filters.transaction)}`;
    if (filters.min_price) url += `&min_price=${filters.min_price}`;
    if (filters.max_price) url += `&max_price=${filters.max_price}`;
    if (filters.bedrooms) url += `&bedrooms=${filters.bedrooms}`;
    if (filters.facing) url += `&facing=${encodeURIComponent(filters.facing)}`;
    if (filters.approved) url += `&approved=${encodeURIComponent(filters.approved)}`;

    const sortVal = document.getElementById('sortBy')?.value;
    if (sortVal === 'price_asc') url += '&sort_by=price&order=asc';
    else if (sortVal === 'price_desc') url += '&sort_by=price&order=desc';
    else if (sortVal === 'views') url += '&sort_by=views&order=desc';
    else url += '&sort_by=created_at&order=desc';

    try {
      const r = await fetch(url);
      if (!r.ok) throw new Error('API error');
      const data = await r.json();
      const props = Array.isArray(data) ? data : (Array.isArray(data.properties) ? data.properties : []);
      allProps = props;
      renderProps(allProps);
      return;
    } catch (e) {
      allProps = Array.isArray(window.properties) ? window.properties : [];
      renderProps(allProps);
    }
  }

  function showSkeletons() {
    const grid = document.getElementById(gridId);
    if (!grid) return;
    grid.innerHTML = Array(6).fill(0).map(() => `
      <div class="card-skeleton">
        <div class="sk-img skeleton"></div>
        <div class="sk-body">
          <div class="sk-line skeleton"></div>
          <div class="sk-line w60 skeleton"></div>
          <div class="sk-line w40 skeleton"></div>
        </div>
      </div>`).join('');
  }

  function renderProps(props) {
    const grid = document.getElementById(gridId);
    if (!grid) return;
    const visibleProps = props.slice(0, homePageLimit);
    const countEl = document.getElementById('resultCount');
    if (countEl) countEl.textContent = `${visibleProps.length} properties found`;
    if (!visibleProps.length) {
      grid.innerHTML = `<div class="no-results" style="grid-column:1/-1"><div class="no-results-icon">🏚️</div><h3>No properties found</h3><p>Try adjusting your filters or searching differently.</p></div>`;
      return;
    }
    grid.innerHTML = visibleProps.map(p => renderCard(p)).join('');
  }

  function renderCard(p) {
    const price = formatPrice(p.price, p.price_unit, p.price_text);
    const icons = {'Residential Plot':'🏞️','Residential Land / Plot':'🏞️','Villa':'🏡','House':'🏠','Apartment':'🏢','Commercial Space':'🏪','Shop / Showroom':'🏪','Office Space':'🏢','Agricultural Land':'🌾','Farm House':'🌾','Warehouse / Godown':'🏬'};
    const icon = icons[p.type] || '🏠';
    const dtcpTag = p.is_dtcp ? '<span class="prop-tag tag-dtcp">DTCP</span>' : '';
    const cmdaTag = p.is_cmda ? '<span class="prop-tag tag-cmda">CMDA</span>' : '';
    const detailUrl = new URL(p.detail_url || `/Home/PropertyDetail?id=${encodeURIComponent(p.id)}`, window.location.origin).href;
    const shareText = encodeURIComponent(`${p.title || 'Property'}\nPrice: ${p.price_text || price.replace(/<[^>]*>/g, '')}\nLocation: ${p.location || 'Coimbatore'}\n${detailUrl}`);
    const isSaved = savedPropertyIds.has(normalizeId(p.id));
    const watchlistButton = accessToken
      ? `<button type="button" class="watchlist-btn ${isSaved ? 'saved' : ''}" data-watchlist-id="${escapeHtml(p.id)}" aria-label="${isSaved ? 'Remove from watchlist' : 'Add to watchlist'}" title="${isSaved ? 'Saved in watchlist' : 'Add to watchlist'}" onclick="toggleWatchlist('${p.id}', event)"><i class="${isSaved ? 'fas' : 'far'} fa-heart"></i><span>${isSaved ? 'Saved' : 'Save'}</span></button>`
      : '';
    return `
      <div class="prop-card property-list-card" id="card_${p.id}">
        <div class="prop-img ${p.image_url ? 'has-photo' : ''}" onclick="openDetail('${p.id}')">
          ${p.image_url ? `<img class="property-image-backdrop" src="${escapeHtml(p.image_url)}" alt="" aria-hidden="true" loading="lazy" decoding="async"><img class="property-image-main" src="${escapeHtml(p.image_url)}" alt="${escapeHtml(p.title || 'Property')}" loading="lazy" decoding="async">` : `<div class="prop-img-icon">${icon}</div>`}
          <div class="prop-badge">${p.badge || p.transaction || 'Sell'}</div>
          ${watchlistButton}
        </div>
        <div class="prop-body" onclick="openDetail('${p.id}')">
          <div class="prop-badges">${dtcpTag}${cmdaTag}</div>
          <div class="prop-price">${price}</div>
          <div class="prop-title">${escapeHtml(p.title || 'Untitled Property')}</div>
          <div class="prop-loc">📍 ${escapeHtml(p.location || 'Coimbatore')}</div>
          <div class="prop-meta">
            ${p.area ? `<div class="prop-meta-i"><strong>${escapeHtml(p.area + ' ' + (p.area_unit || ''))}</strong>Area</div>` : ''}
            ${p.bedrooms ? `<div class="prop-meta-i"><strong>${escapeHtml(p.bedrooms + ' BHK')}</strong>Config</div>` : ''}
            ${p.facing ? `<div class="prop-meta-i"><strong>${escapeHtml(p.facing)}</strong>Facing</div>` : ''}
            ${p.approved ? `<div class="prop-meta-i"><strong>${escapeHtml(p.approved)}</strong>Approval</div>` : ''}
          </div>
          <div class="property-card-actions">
            <a class="btn-whatsapp-share" href="https://wa.me/?text=${shareText}" target="_blank" rel="noopener noreferrer" onclick="event.stopPropagation()"><i class="fab fa-whatsapp"></i> Share</a>
          </div>
        </div>
      </div>`;
  }

  async function loadSavedWatchlist() {
    accessToken = await getValidAccessToken();
    if (!accessToken) return;
    try {
      const response = await fetch('/user/watchlist', {
        headers: { Authorization: `Bearer ${accessToken}` }
      });
      if (!response.ok) return;
      const items = await response.json();
      savedPropertyIds = new Set((Array.isArray(items) ? items : []).map(item => normalizeId(item.id || item.Id)));
    } catch (_) {
      savedPropertyIds = new Set();
    }
  }

  window.toggleWatchlist = async function(id, event) {
    if (event) {
      event.preventDefault();
      event.stopPropagation();
    }

    accessToken = await getValidAccessToken();
    if (!accessToken) {
      window.location.href = `/signin?returnUrl=${encodeURIComponent(window.location.pathname + window.location.search)}`;
      return;
    }

    const cleanId = normalizeId(id);
    const wasSaved = savedPropertyIds.has(cleanId);
    setWatchlistState(cleanId, !wasSaved);

    try {
      const response = await fetch(`/properties/${encodeURIComponent(cleanId)}/watchlist`, {
        method: wasSaved ? 'DELETE' : 'POST',
        headers: { Authorization: `Bearer ${accessToken}` }
      });

      if (response.status === 401 && await refreshAccessToken()) return window.toggleWatchlist(id, event);
      if (response.status === 401) return redirectToSignIn();

      if (!response.ok) throw new Error('Watchlist update failed.');
      showToast(wasSaved ? 'Removed from watchlist.' : 'Added to watchlist.', 'success');
    } catch (error) {
      setWatchlistState(cleanId, wasSaved);
      showToast('Could not update watchlist. Please try again.', 'error');
    }
  };

  async function getValidAccessToken() {
    return localStorage.getItem('stm_access_token') || await refreshAccessToken();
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
      localStorage.setItem('stm_access_token', data.accessToken || '');
      localStorage.setItem('stm_refresh_token', data.refreshToken || refreshToken);
      if (data.user) localStorage.setItem('stm_user', JSON.stringify(data.user));
      accessToken = data.accessToken || '';
      return accessToken;
    } catch (_) {
      return '';
    }
  }

  function redirectToSignIn() {
    window.location.href = `/signin?returnUrl=${encodeURIComponent(window.location.pathname + window.location.search)}`;
  }

  function setWatchlistState(id, saved) {
    if (saved) savedPropertyIds.add(id);
    else savedPropertyIds.delete(id);

    document.querySelectorAll(`[data-watchlist-id="${CSS.escape(id)}"]`).forEach(button => {
      button.classList.toggle('saved', saved);
      button.setAttribute('aria-label', saved ? 'Remove from watchlist' : 'Add to watchlist');
      button.setAttribute('title', saved ? 'Saved in watchlist' : 'Add to watchlist');
      button.innerHTML = `<i class="${saved ? 'fas' : 'far'} fa-heart"></i><span>${saved ? 'Saved' : 'Save'}</span>`;
    });
  }

  function formatPrice(price, unit, priceText) {
    if (!price && priceText) return escapeHtml(priceText);
    if (!price) return 'Price on request';
    const n = Number(price) || 0;
    if (!n && priceText) return escapeHtml(priceText);
    if (unit === 'per_month') return `₹${Math.round(n/1000)}K <small>/ month</small>`;
    if (n >= 10000000) return `₹${(n/10000000).toFixed(2)} Cr`;
    if (n >= 100000) return `₹${(n/100000).toFixed(1)}L`;
    return `₹${n.toLocaleString('en-IN')}`;
  }

  async function runAiSearch(query) {
    showSkeletons();
    const countEl = document.getElementById('resultCount');
    if (countEl) countEl.textContent = '✨ AI is searching...';
    const banner = document.getElementById('aiResultBanner');
    if (banner) banner.style.display = 'none';

    try {
      const r = await fetch(`${API}/ai/search`, {
        method: 'POST', headers: {'Content-Type':'application/json'},
        body: JSON.stringify({ query })
      });
      const d = await r.json();
      if (banner) {
        banner.style.display = 'flex';
        banner.innerHTML = `
          <div class="ai-result-banner">
            <div class="ai-result-msg">✨ <strong>AI understood:</strong> ${escapeHtml(d.message || 'search request')}</div>
            <button class="ai-result-close" onclick="this.parentElement.parentElement.style.display='none'">✕</button>
          </div>`;
      }
      if (d.properties?.length) {
        allProps = d.properties;
        renderProps(d.properties);
      } else {
        renderProps([]);
      }
    } catch (e) {
      showToast('AI search unavailable. Showing all properties.', 'error');
      loadProperties({}, 1);
    }
  }

  function goToPropertyListAiSearch(query) {
    const params = new URLSearchParams({ aiQuery: query });
    window.location.href = `/properties?${params.toString()}`;
  }

  window.doAiSearch = function() {
    const q = document.getElementById('heroAiInput')?.value.trim();
    if (!q) return;
    goToPropertyListAiSearch(q);
  };

  window.doSideAiSearch = function() {
    const q = document.getElementById('sideAiInput')?.value.trim();
    if (!q) return;
    goToPropertyListAiSearch(q);
  };

  window.doHeroSearch = function() {
    const type = document.getElementById('heroType')?.value;
    const loc = document.getElementById('heroLocation')?.value;
    const budget = document.getElementById('heroBudget')?.value;
    const transaction = document.querySelector('.search-card .tabs .tab.active')?.dataset.transaction;
    const params = new URLSearchParams();
    if (transaction) params.set('transaction', transaction);
    if (type) params.set('propertyType', type);
    if (loc) params.set('location', loc);
    if (budget) {
      const [min,max] = budget.split(',');
      if (Number(min)) params.set('minPrice', String(Number(min) / 100000));
      if (Number(max)) params.set('maxPrice', String(Number(max) / 100000));
    }
    const query = params.toString();
    window.location.href = `/properties${query ? `?${query}` : ''}`;
  };

  window.selectHeroTransaction = function(button) {
    document.querySelectorAll('.search-card .tabs .tab').forEach(tab => tab.classList.remove('active'));
    button?.classList.add('active');
  };

  function normalizeId(id) {
    return String(id);
  }

  async function openDetail(id) {
    const cleanId = normalizeId(id);
    const prop = allProps.find(p => normalizeId(p.id) === cleanId);
    window.location.href = prop?.detail_url || `/Home/PropertyDetail?id=${encodeURIComponent(cleanId)}`;
    return;

    const overlay = document.getElementById('detailOverlay');
    const content = document.getElementById('detailContent');
    if (!overlay || !content) return;
    overlay.classList.add('open');
    content.innerHTML = '<div style="padding:40px;text-align:center">Loading...</div>';

    if (prop) return renderDetail(prop);
    try {
      const r = await fetch(`${API}/properties/${cleanId}`);
      if (r.ok) {
        const data = await r.json();
        renderDetail(data);
      } else {
        renderDetail({ id: cleanId, title: 'Property ' + cleanId, description: 'Details unavailable.' });
      }
    } catch (e) {
      renderDetail({ id: cleanId, title: 'Property ' + cleanId, description: 'Details unavailable.' });
    }
  }

  function renderDetail(p) {
    const price = formatPrice(p.price, p.price_unit, p.price_text);
    const icons = {'Residential Plot':'🏞️','Residential Land / Plot':'🏞️','Villa':'🏡','House':'🏠','Apartment':'🏢','Commercial Space':'🏪','Shop / Showroom':'🏪','Office Space':'🏢','Agricultural Land':'🌾','Farm House':'🌾','Warehouse / Godown':'🏬'};
    const icon = icons[p.type] || '🏠';
    document.getElementById('detailContent').innerHTML = `
      <div style="display:flex;align-items:center;gap:16px;margin-bottom:24px">
        <div style="width:80px;height:80px;background:var(--bg);display:flex;align-items:center;justify-content:center;font-size:36px;flex-shrink:0">${icon}</div>
        <div>
          <div style="font-size:10px;text-transform:uppercase;letter-spacing:.15em;color:var(--primary);margin-bottom:6px">${escapeHtml(p.type || '')} • ${escapeHtml((p.transaction || '').toUpperCase())}</div>
          <h2 style="font-family:var(--font-head);font-size:22px;line-height:1.2">${escapeHtml(p.title || 'Untitled Property')}</h2>
          <div style="color:var(--text-light);font-size:13px;margin-top:4px">📍 ${escapeHtml(p.location || p.address || 'Coimbatore')}</div>
        </div>
      </div>
      <div style="font-family:var(--font-head);font-size:34px;color:var(--primary);margin-bottom:20px">${price}</div>
      <div class="detail-grid">
        <div>
          <p style="font-size:14px;color:var(--text-light);line-height:1.8;margin-bottom:20px">${escapeHtml(p.description || 'Detailed property description is not available.')}</p>
          <div class="detail-specs">
            ${p.area ? `<div class="spec-item"><div class="spec-label">Area</div><div class="spec-val">${escapeHtml(p.area + ' ' + (p.area_unit || ''))}</div></div>` : ''}
            ${p.bedrooms ? `<div class="spec-item"><div class="spec-label">Bedrooms</div><div class="spec-val">${escapeHtml(p.bedrooms + ' BHK')}</div></div>` : ''}
            ${p.facing ? `<div class="spec-item"><div class="spec-label">Facing</div><div class="spec-val">${escapeHtml(p.facing)}</div></div>` : ''}
            ${p.approved ? `<div class="spec-item"><div class="spec-label">Approval</div><div class="spec-val">${escapeHtml(p.approved)}</div></div>` : ''}
            ${p.road_width ? `<div class="spec-item"><div class="spec-label">Road Width</div><div class="spec-val">${escapeHtml(p.road_width + ' ft')}</div></div>` : ''}
            ${p.distance_main_road ? `<div class="spec-item"><div class="spec-label">From Main Road</div><div class="spec-val">${escapeHtml(p.distance_main_road + ' m')}</div></div>` : ''}
          </div>
          ${p.amenities?.length ? `<div style="font-size:11px;text-transform:uppercase;letter-spacing:.1em;color:var(--text-light);margin-bottom:10px">Amenities</div><div class="amenity-list">${p.amenities.map(a => `<span class="amenity-tag">${escapeHtml(a)}</span>`).join('')}</div>` : ''}
        </div>
        <div>
          <div style="background:var(--bg);padding:24px;border-radius:18px">
            <div style="font-family:var(--font-head);font-size:18px;margin-bottom:4px">${escapeHtml(p.agent_name || 'STM Team')}</div>
            <div style="font-size:12px;color:var(--text-light);margin-bottom:16px">Property Expert</div>
            <div style="font-size:13px;color:var(--text-light);margin-bottom:16px">📞 ${escapeHtml(p.agent_phone || '+91 98765 43210')}</div>
            <div class="inquiry-form">
              <label>Your Name</label><input type="text" id="iqName" placeholder="Full name">
              <label>Phone</label><input type="tel" id="iqPhone" placeholder="+91 XXXXX XXXXX">
              <label>Message</label><textarea id="iqMsg" style="height:70px">I am interested in this property. Please contact me.</textarea>
              <button class="btn-submit" onclick="submitInquiry('${p.id}')">Send Inquiry →</button>
              <button style="width:100%;padding:11px;background:transparent;color:var(--text);border:1px solid var(--border);font-size:12px;cursor:pointer;font-family:var(--font-body);margin-top:8px" onclick="quickChat('Tell me more about ${escapeHtml(p.title || 'this property')} in ${escapeHtml(p.location || 'Coimbatore')}')">Ask AI About This Property ✨</button>
            </div>
          </div>
          <div style="font-size:11px;color:var(--text-light);margin-top:12px;text-align:center">👁️ ${escapeHtml(p.views || '0')} people viewed this property</div>
        </div>
      </div>`;
  }

  window.closeDetail = function() {
    document.getElementById('detailOverlay')?.classList.remove('open');
  };

  window.openDetail = openDetail;

  window.toggleCompare = function(id) {
    const cleanId = normalizeId(id);
    const prop = allProps.find(p => normalizeId(p.id) === cleanId);
    if (!prop) return;
    const idx = compareList.findIndex(p => normalizeId(p.id) === cleanId);
    if (idx >= 0) compareList.splice(idx, 1);
    else {
      if (compareList.length >= 4) { showToast('Max 4 properties can be compared', 'error'); return; }
      compareList.push(prop);
    }
    updateCompareBtnState(cleanId);
    renderCompareBar();
    updateCompareTab();
  };

  function updateCompareBtnState(id) {
    const btn = document.querySelector(`#card_${id} .prop-compare-btn`);
    if (!btn) return;
    const added = compareList.some(p => normalizeId(p.id) === normalizeId(id));
    btn.textContent = added ? '✓ Added' : '+ Compare';
    btn.classList.toggle('added', added);
  }

  function renderCompareBar() {
    const bar = document.getElementById('compareBar');
    const items = document.getElementById('compareItems');
    if (!bar || !items) return;
    if (!compareList.length) { bar.classList.remove('show'); items.innerHTML = ''; return; }
    bar.classList.add('show');
    items.innerHTML = compareList.map(p => `
      <div class="compare-chip">
        <div class="ci-thumb">${escapeHtml((p.title||'').slice(0,2))}</div>
        <div class="ci-body"><div class="ci-title">${escapeHtml((p.title || '').slice(0,28))}</div><div class="ci-price">${formatPrice(p.price,p.price_unit)}</div></div>
        <button onclick="toggleCompare('${p.id}')">✕</button>
      </div>
    `).join('');
  }

  function updateCompareTab() {
    const container = document.getElementById('compareTabContent');
    if (!container) return;
    if (!compareList.length) {
      container.innerHTML = `<p style="color:var(--warm);font-size:14px">👈 Go to Properties tab and click "+ Compare" on any property card to add it here.</p>`;
      return;
    }
    if (compareList.length < 2) {
      container.innerHTML = `<p style="color:var(--text-light);font-size:14px">Select at least 2 properties to compare. ${compareList.length} selected.</p>`;
      return;
    }
    container.innerHTML = `<p style="color:var(--text-light);font-size:14px">${compareList.length} properties selected. Click Compare Now to review them.</p>`;
  }

  window.clearCompare = function() {
    compareList.forEach(p => {
      const btn = document.querySelector(`#card_${p.id} .prop-compare-btn`);
      if (btn) { btn.textContent = '+ Compare'; btn.classList.remove('added'); }
    });
    compareList = [];
    renderCompareBar();
    updateCompareTab();
  };

  async function doCompare() {
    if (compareList.length < 2) { showToast('Select at least 2 properties to compare', 'error'); return; }
    showMainTab('compare', document.querySelectorAll('.main-tab')[3]);
    const container = document.getElementById('compareTabContent');
    if (container) container.innerHTML = '<div style="padding:30px;text-align:center;color:var(--text-light)">🤖 AI is analyzing properties...</div>';

    try {
      const ids = compareList.map(p => p.id);
      const r = await fetch(`${API}/ai/compare`, {
        method: 'POST', headers: {'Content-Type':'application/json'},
        body: JSON.stringify({ property_ids: ids })
      });
      const d = await r.json();
      renderCompareModal(d);
    } catch (e) {
      renderCompareModal({ properties: compareList });
    }
  }

  function renderCompareResult(d) {
    const props = d.properties || compareList;
    const ai = d.ai_analysis;
    const container = document.getElementById('compareTabContent');
    if (!container) return;
    container.innerHTML = `
      <div style="margin-bottom:24px">
        <table class="compare-table">
          <tr><th>Feature</th>${props.map(p => `<th>${escapeHtml((p.title || '').slice(0,30))}</th>`).join('')}</tr>
          <tr><td>Price</td>${props.map(p => `<td>${formatPrice(p.price, p.price_unit)}</td>`).join('')}</tr>
          <tr><td>Type</td>${props.map(p => `<td>${escapeHtml(p.type || 'N/A')}</td>`).join('')}</tr>
          <tr><td>Area</td>${props.map(p => `<td>${escapeHtml(p.area ? p.area + ' ' + (p.area_unit||'') : 'N/A')}</td>`).join('')}</tr>
          <tr><td>Location</td>${props.map(p => `<td>${escapeHtml(p.location || 'N/A')}</td>`).join('')}</tr>
          <tr><td>Bedrooms</td>${props.map(p => `<td>${escapeHtml(p.bedrooms ? p.bedrooms + ' BHK' : 'N/A')}</td>`).join('')}</tr>
          <tr><td>Facing</td>${props.map(p => `<td>${escapeHtml(p.facing || 'N/A')}</td>`).join('')}</tr>
          <tr><td>Approval</td>${props.map(p => `<td>${escapeHtml(p.approved || 'N/A')}</td>`).join('')}</tr>
        </table>
      </div>
      ${ai ? `<div style="background:var(--dark);padding:28px;color:#fff;margin-top:20px">
          <div style="font-family:var(--font-head);font-size:20px;color:var(--primary);margin-bottom:16px">🤖 AI Analysis</div>
          <p style="font-size:14px;color:rgba(255,255,255,.75);line-height:1.7;margin-bottom:20px">${escapeHtml(ai.overall_recommendation || '')}</p>
          ${ai.buyer_profiles ? `<div style="font-size:11px;text-transform:uppercase;letter-spacing:.1em;color:rgba(255,255,255,.4);margin-bottom:12px">Best For Each Buyer</div><div style="display:grid;grid-template-columns:repeat(3,1fr);gap:12px">${ai.buyer_profiles.map(bp => {
            const winProp = props.find(p => p.id === bp.recommended);
            return `<div style="background:rgba(255,255,255,.05);padding:16px"><div style="font-size:11px;color:var(--primary);margin-bottom:6px">${escapeHtml(bp.profile)}</div><div style="font-size:13px;font-weight:500">${escapeHtml(winProp?.title?.slice(0,40) || bp.recommended)}</div><div style="font-size:12px;color:rgba(255,255,255,.45);margin-top:4px">${escapeHtml(bp.reason)}</div></div>`;
          }).join('')}</div>` : ''}
        </div>` : ''}`;
  }

  function renderCompareModal(d) {
    const props = d && (d.properties || d) || compareList;
    const ai = d?.ai_analysis;
    const container = document.getElementById('compareModalContent');
    if (!container) return;
    container.innerHTML = `
      <div style="margin-bottom:18px;display:flex;justify-content:space-between;align-items:center">
        <div style="font-size:18px;font-weight:700">Compare Properties (${props.length})</div>
        <div><button onclick="closeCompareModal()" style="background:transparent;border:1px solid var(--border);padding:8px 12px;border-radius:8px;cursor:pointer">Close</button></div>
      </div>
      <div style="overflow:auto">
        <table class="compare-table" style="width:100%">
          <tr><th>Feature</th>${props.map(p => `<th style=\"min-width:220px;\">${escapeHtml((p.title||'').slice(0,30))}</th>`).join('')}</tr>
          <tr><td>Price</td>${props.map(p => `<td>${formatPrice(p.price, p.price_unit)}</td>`).join('')}</tr>
          <tr><td>Type</td>${props.map(p => `<td>${escapeHtml(p.type || 'N/A')}</td>`).join('')}</tr>
          <tr><td>Area</td>${props.map(p => `<td>${escapeHtml(p.area ? p.area + ' ' + (p.area_unit||'') : 'N/A')}</td>`).join('')}</tr>
          <tr><td>Location</td>${props.map(p => `<td>${escapeHtml(p.location || 'N/A')}</td>`).join('')}</tr>
          <tr><td>Bedrooms</td>${props.map(p => `<td>${escapeHtml(p.bedrooms ? p.bedrooms + ' BHK' : 'N/A')}</td>`).join('')}</tr>
          <tr><td>Facing</td>${props.map(p => `<td>${escapeHtml(p.facing || 'N/A')}</td>`).join('')}</tr>
          <tr><td>Approval</td>${props.map(p => `<td>${escapeHtml(p.approved || 'N/A')}</td>`).join('')}</tr>
        </table>
      </div>
      ${ai ? `<div style="background:var(--dark);padding:18px;color:#fff;margin-top:16px">` +
        `<div style="font-weight:700;color:var(--primary);margin-bottom:8px">AI Analysis</div><div style="color:rgba(255,255,255,.8)">${escapeHtml(ai.overall_recommendation || '')}</div></div>` : ''}
    `;
    const modal = document.getElementById('compareModal');
    if (modal) modal.classList.add('open');
  }

  window.closeCompareModal = function() {
    document.getElementById('compareModal')?.classList.remove('open');
  };

  function renderBasicCompare() {
    const props = compareList;
    const container = document.getElementById('compareTabContent');
    if (!container) return;
    container.innerHTML = `
      <table class="compare-table">
        <tr><th>Feature</th>${props.map(p=>`<th>${escapeHtml((p.title||'').slice(0,28))}</th>`).join('')}</tr>
        <tr><td>Price</td>${props.map(p=>`<td>${formatPrice(p.price,p.price_unit)}</td>`).join('')}</tr>
        <tr><td>Type</td>${props.map(p=>`<td>${escapeHtml(p.type||'N/A')}</td>`).join('')}</tr>
        <tr><td>Area</td>${props.map(p=>`<td>${escapeHtml(p.area ? p.area + ' ' + (p.area_unit||'') : 'N/A')}</td>`).join('')}</tr>
        <tr><td>Location</td>${props.map(p=>`<td>${escapeHtml(p.location||'N/A')}</td>`).join('')}</tr>
      </table>
      <p style="color:var(--text-light);font-size:13px;margin-top:16px">⚠️ AI comparison unavailable. Showing basic comparison.</p>`;
  }

  window.doValuation = async function() {
    const loc = document.getElementById('valLocation')?.value;
    const type = document.getElementById('valType')?.value;
    const area = document.getElementById('valArea')?.value;
    const unit = document.getElementById('valAreaUnit')?.value;
    const age = document.getElementById('valAge')?.value;
    const facing = document.getElementById('valFacing')?.value;
    const road = document.getElementById('valRoad')?.value;
    const dist = document.getElementById('valDist')?.value;
    const amenities = [...document.querySelectorAll('#tab-valuation input[type=checkbox]:checked')].map(i=>i.value);
    const result = document.getElementById('valuationResult');
    if (!result) return;
    result.innerHTML = '<div style="padding:20px;color:var(--text-light)">✨ AI is calculating valuation...</div>';
    try {
      const r = await fetch(`${API}/ai/valuation`, {
        method:'POST', headers:{'Content-Type':'application/json'},
        body: JSON.stringify({
          location: loc, property_type: type,
          area: Number(area), area_unit: unit,
          age_years: Number(age), facing,
          amenities, road_width: Number(road), distance_from_main_road: Number(dist)
        })
      });
      const d = await r.json();
      renderValuation(d, loc, type, area, unit);
    } catch (e) {
      renderDemoValuation(loc, type, area, unit);
    }
  };

  function renderValuation(d, loc, type, area, unit) {
    const minValue = Number(d.min_value_lakhs || 0);
    const maxValue = Number(d.max_value_lakhs || 0);
    const mid = ((minValue + maxValue) / 2).toFixed(1);
    const trendColor = d.market_trend === 'rising' ? '#3B6D11' : d.market_trend === 'declining' ? '#E24B4A' : '#C9A84C';
    document.getElementById('valuationResult').innerHTML = `
      <div class="valuation-result">
        <div style="font-size:11px;text-transform:uppercase;letter-spacing:.15em;color:rgba(255,255,255,.4)">Estimated Market Value</div>
        <div class="val-price">₹${mid} Lakhs</div>
        <div class="val-range">Range: ₹${minValue}L – ₹${maxValue}L</div>
        <div style="margin-top:10px;display:inline-block;padding:4px 14px;background:${trendColor};font-size:11px;text-transform:uppercase;letter-spacing:.1em">Market: ${escapeHtml(d.market_trend || 'Stable')}</div>
        <div class="val-grid">
          <div class="val-box"><div class="val-box-label">Price per ${escapeHtml(d.unit || unit)}</div><div class="val-box-val">₹${Number(d.price_per_unit || 0).toLocaleString('en-IN')}</div></div>
          <div class="val-box"><div class="val-box-label">1-Year Appreciation</div><div class="val-box-val">${escapeHtml(d.investment_outlook?.['1_year'] || '8-12%')}</div></div>
          <div class="val-box"><div class="val-box-label">5-Year Appreciation</div><div class="val-box-val">${escapeHtml(d.investment_outlook?.['5_year'] || '45-65%')}</div></div>
          <div class="val-box"><div class="val-box-label">Location</div><div class="val-box-val">${escapeHtml(loc)}</div></div>
        </div>
        ${d.key_factors ? `<div class="val-factors">${d.key_factors.map(f => `<div class="val-factor">✓ ${escapeHtml(f)}</div>`).join('')}</div>` : ''}
        ${d.recommendation ? `<div style="margin-top:16px;padding:14px;background:rgba(201,168,76,.1);border-left:3px solid var(--primary);font-size:13px;color:rgba(255,255,255,.85);line-height:1.7">${escapeHtml(d.recommendation)}</div>` : ''}
      </div>`;
  }

  function renderDemoValuation(loc, type, area, unit) {
    document.getElementById('valuationResult').innerHTML = `<div class="valuation-result"><div style="font-size:14px;color:var(--text-light)">AI valuation unavailable. Please try again later.</div></div>`;
  }

  window.doInvestmentAdvice = function() {
    const budget = document.getElementById('invBudget')?.value;
    const purpose = document.getElementById('invPurpose')?.value;
    const risk = document.getElementById('invRisk')?.value;
    const loc = document.getElementById('invLocation')?.value;
    const result = document.getElementById('investResult');
    if (!result) return;
    result.innerHTML = '<div style="padding:20px;color:var(--text-light)">✨ AI is generating investment advice...</div>';
    setTimeout(() => {
      result.innerHTML = `<div style="background:var(--bg);padding:24px;border-radius:18px;line-height:1.7;color:var(--text)"><strong style="display:block;margin-bottom:10px">Investment Advice</strong>Based on your budget of ₹${escapeHtml(budget)} Lakhs and ${escapeHtml(purpose)}, we recommend looking at ${escapeHtml(loc || 'Saravanampatty')} for balanced return and stability. A ${escapeHtml(risk)} risk profile is best matched with gated community villas and DTCP-approved plots.</div>`;
    }, 500);
  };

  window.openChat = function() {
    document.getElementById('chatbot-fab')?.click();
  };

  function escapeHtml(str) {
    return String(str || '').replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;').replace(/"/g,'&quot;');
  }

  async function submitInquiry(propId) {
    const name = document.getElementById('iqName')?.value.trim();
    const phone = document.getElementById('iqPhone')?.value.trim();
    const msg = document.getElementById('iqMsg')?.value.trim();
    if (!name || !phone) { showToast('Please fill name and phone', 'error'); return; }
    try {
      const response = await fetch('/api/inquiry', {
        method: 'POST', headers: {'Content-Type':'application/json'},
        body: JSON.stringify({ property_id: propId, name, phone, message: msg })
      });
      if (response.ok) {
        showToast('✓ Inquiry sent! Team will contact you soon.', 'success');
      } else {
        showToast('Inquiry could not be sent. Please try later.', 'error');
      }
    } catch (e) {
      showToast('Inquiry could not be sent. Please try later.', 'error');
    }
  }

  function quickChat(msg) {
    openChat();
    const input = document.getElementById('chat-input');
    if (!input) return;
    input.value = msg;
    document.getElementById('chat-send')?.click();
  }

  function showToast(message, type='success') {
    let toast = document.getElementById('toast');
    if (!toast) {
      toast = document.createElement('div');
      toast.id = 'toast';
      toast.className = 'toast';
      document.body.appendChild(toast);
    }
    toast.textContent = message;
    toast.className = `toast show ${type}`;
    setTimeout(() => toast.className = 'toast', 3200);
  }

  document.addEventListener('DOMContentLoaded', () => {
    setTimeout(async () => {
      await loadSavedWatchlist();
      await loadProperties();
    }, 80);
  });
})();
