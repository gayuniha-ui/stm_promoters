/* ===================================================
   STM Promoters - AI Chatbot
=================================================== */

(function () {
  const fab = document.getElementById('chatbot-fab');
  const fabIcon = document.getElementById('fab-icon');
  const fabBadge = document.getElementById('fab-badge');
  const win = document.getElementById('chatbot-window');
  const msgBox = document.getElementById('chat-messages');
  const typingEl = document.getElementById('chat-typing');
  const inputEl = document.getElementById('chat-input');
  const sendBtn = document.getElementById('chat-send');
  const closeBtn = document.getElementById('chat-close');
  const clearBtn = document.getElementById('chat-clear');
  const statusEl = document.getElementById('chat-status');
  const suggsEl = document.getElementById('chat-suggestions');

  let isOpen = false;
  let isTyping = false;
  let history = [];

  const CONTACT_PROTECTED_REPLY = 'Contact details are protected for privacy. Please click the Contact Owner or Schedule Site Visit button. Our team will assist you.';
  const PROPERTY_ONLY_REPLY = 'I can help only with property-related enquiries. Please ask about property location, price, type, amenities, approval, or site visit.';
  const PROPERTY_TERMS = [
    'property', 'properties', 'plot', 'plots', 'land', 'site', 'villa', 'house', 'home', 'flat', 'apartment',
    'commercial', 'office', 'shop', 'warehouse', 'farm', 'agricultural', 'real estate', 'buy', 'sell', 'rent',
    'lease', 'price', 'cost', 'budget', 'rate', 'lakh', 'lakhs', 'crore', 'location', 'area', 'sqft', 'cent',
    'cents', 'acre', 'bhk', 'bedroom', 'bathroom', 'facing', 'dtcp', 'cmda', 'approval', 'approved', 'amenity',
    'amenities', 'school', 'schools', 'hospital', 'hospitals', 'college', 'colleges', 'it park', 'nearby',
    'compare', 'comparison', 'visit', 'schedule', 'book', 'growth', 'appreciation', 'future', 'investment',
    'scope', 'roi', 'returns', 'demand', 'development', 'develop', 'trend', 'after 2 years', 'saravanampatti', 'keeranatham', 'ganapathy',
    'peelamedu', 'singanallur', 'sulur', 'coimbatore'
  ];
  const GREETING_TERMS = ['hi', 'hello', 'hey', 'vanakkam', 'good morning', 'good afternoon', 'good evening'];
  const CONTACT_TERMS = [
    'phone', 'mobile', 'number', 'contact', 'call', 'whatsapp', 'email', 'mail', 'owner contact',
    'owner phone', 'owner number', 'agent contact', 'agent phone', 'agent number', 'broker contact',
    'personal details', 'aadhaar', 'aadhar', 'pan', 'id proof', 'bank', 'payment', 'upi', 'account number',
    'ifsc', 'address proof'
  ];
  const BLOCKED_TERMS = [
    'politics', 'political', 'religion', 'religious', 'adult', 'medical', 'doctor', 'medicine', 'legal',
    'lawyer', 'court', 'chatgpt', 'joke', 'recipe', 'movie', 'cricket', 'weather', 'news', 'coding',
    'programming', 'homework'
  ];
  const LOCATION_ALIASES = {
    saravanampatti: ['saravanampatty', 'saravanpatty', 'saravanpatti', 'saravanmpatti', 'saeavanampatti', 'saravanam patti'],
    gandhipuram: ['gandipuram', 'gandipurm', 'gandhi puram'],
    keeranatham: ['keeranathm', 'keeranatham it park', 'keeranatham layout'],
    peelamedu: ['peelamadu'],
    singanallur: ['singanallor'],
    vadavalli: ['vadavali'],
    thudiyalur: ['thudialur']
  };

  const PROPERTIES = [
    { id:1, title:"5.5 Cents near Prozone Mall", location:"Prozone Mall, Saravanampatty", price:"₹15 Lakhs/Cent (Negotiable)", size:"5.50 cents", type:"Sell", dtcp:true },
    { id:2, title:"5.5 Cents near Keeranatham IT Park", location:"Keeranatham IT Park", price:"₹17 Lakhs per cent", size:"5.50 cents", type:"Sell", dtcp:false },
    { id:3, title:"DTCP Approved Plots in Keeranatham Layout", location:"Keeranatham Layout", price:"₹12.90 Lakhs per cent", size:"1.00 cents", type:"Sell", dtcp:true },
    { id:4, title:"3.25 Cents near Aditya College", location:"Aditya College, Sathy Road", price:"₹15 Lakhs per cent", size:"3.25 cents", type:"Sell", dtcp:true },
    { id:5, title:"5.5 Cents near Chitra Nagar", location:"Chitra Nagar, Amman Kovil", price:"₹22 Lakhs per cent", size:"5.50 cents", type:"Sell", dtcp:false },
    { id:6, title:"Residential Plot at Ganapathy", location:"Ganapathy, Coimbatore", price:"₹18 Lakhs per cent", size:"3.00 cents", type:"Sell", dtcp:true }
  ];

  if (!fab || !win || !msgBox || !inputEl || !sendBtn || !closeBtn || !clearBtn) return;

  fab.addEventListener('click', toggleChat);
  closeBtn.addEventListener('click', () => closeChat());

  function toggleChat() {
    isOpen ? closeChat() : openChat();
  }

  function openChat() {
    isOpen = true;
    win.classList.remove('chatbot-hidden');
    fabIcon.className = 'fas fa-times';
    fabBadge.classList.add('hidden');
    setTimeout(() => inputEl.focus(), 300);
  }

  function closeChat() {
    isOpen = false;
    win.classList.add('chatbot-hidden');
    fabIcon.className = 'fas fa-comment-dots';
  }

  clearBtn.addEventListener('click', () => {
    history = [];
    msgBox.innerHTML = '';
    appendBotMessage('Chat cleared! 👋 How can I help you find your dream property in Coimbatore?');
    suggsEl.style.display = 'block';
  });

  document.querySelectorAll('.suggest-btn').forEach(btn => {
    btn.addEventListener('click', () => {
      const q = btn.dataset.q;
      suggsEl.style.display = 'none';
      sendMessage(q);
    });
  });

  sendBtn.addEventListener('click', () => sendMessage());
  inputEl.addEventListener('keydown', (e) => {
    if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); sendMessage(); }
  });

  inputEl.addEventListener('input', () => {
    inputEl.style.height = 'auto';
    inputEl.style.height = Math.min(inputEl.scrollHeight, 110) + 'px';
  });

  async function sendMessage(overrideText) {
    const text = (overrideText || inputEl.value).trim();
    if (!text || isTyping) return;

    inputEl.value = '';
    inputEl.style.height = 'auto';
    suggsEl.style.display = 'none';

    appendUserMessage(text);
    history.push({ role: 'user', content: text });

    const safety = getChatSafety(text);
    if (safety.blocked) {
      history.push({ role: 'assistant', content: safety.reply });
      appendBotMessage(safety.reply);
      return;
    }

    setTyping(true);

    try {
      const result = await callAI(text);
      history.push({ role: 'assistant', content: result.reply });
      setTyping(false);
      appendBotMessage(result.reply, result.properties || [], result.moreUrl);
    } catch (_) {
      setTyping(false);
      const fallback = getFallbackReply(text);
      history.push({ role: 'assistant', content: fallback.reply });
      appendBotMessage(fallback.reply, fallback.properties || [], fallback.moreUrl);
    }
  }

  async function callAI(userText) {
    try {
      const token = localStorage.getItem('stm_access_token');
      const res = await fetch('/api/chat', {
        method: 'POST',
        headers: token
          ? { 'Content-Type': 'application/json', 'Authorization': `Bearer ${token}` }
          : { 'Content-Type': 'application/json' },
        body: JSON.stringify({ message: userText, history: history.slice(-10) })
      });
      if (res.ok) {
        const data = await res.json();
        if (data.reply) return { reply: data.reply, properties: data.properties || [], moreUrl: data.moreUrl || '' };
      }
    } catch (_) {}
    throw new Error('AI unavailable');
  }

  function getFallbackReply(text) {
    const safety = getChatSafety(text);
    if (safety.blocked) return { reply: safety.reply, properties: [] };

    const t = text.toLowerCase();
    if (isGrowthOutlookQuery(text)) return { reply: getGrowthOutlookReply(text), properties: matchProperties(text), moreUrl: getPropertyListUrl(text) };
    if (t.match(/price|cost|rate|how much|lakhs/)) return { reply: 'Property prices vary by location, approval, size, and property type. I can show matching listings and you can use Contact Owner or Schedule Site Visit for exact pricing help.', properties: matchProperties(text), moreUrl: getPropertyListUrl(text) };
    if (t.match(/dtcp|approved/)) return { reply: 'Yes, there are approved property options in the listings. I found the closest matches below.', properties: matchProperties(text), moreUrl: getPropertyListUrl(text) };
    if (t.match(/post|ad|sell|list/)) return { reply: 'You can post a free property ad from the Post Free Ad page. Our team will review the listing before publishing it.', properties: [] };
    const matched = matchProperties(text);
    if (matched.length) return { reply: `I found ${matched.length} matching properties for you. Please use View Details, Contact Owner, or Schedule Site Visit for the next step.`, properties: matched, moreUrl: getPropertyListUrl(text) };
    return { reply: 'I can help you find properties by location, price, type, BHK, facing, approval, amenities, nearby facilities, comparison, or site visit.', properties: [] };
  }

  function getChatSafety(text) {
    const normalized = normalizeText(text);
    if (!normalized) return { blocked: true, reply: PROPERTY_ONLY_REPLY };

    if (/[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}/i.test(text)
        || /(?:\+?\d[\d\-\s]{7,}\d)/.test(text)
        || containsAny(normalized, CONTACT_TERMS)) {
      return { blocked: true, reply: CONTACT_PROTECTED_REPLY };
    }

    if (containsAny(normalized, BLOCKED_TERMS)) return { blocked: true, reply: PROPERTY_ONLY_REPLY };

    const isGreeting = GREETING_TERMS.some(term => normalized === term || normalized.startsWith(`${term} `));
    if (isGreeting) return { blocked: false };

    return containsAny(normalized, PROPERTY_TERMS)
      ? { blocked: false }
      : { blocked: true, reply: PROPERTY_ONLY_REPLY };
  }

  function normalizeText(value) {
    return value.toLowerCase().replace(/[^\p{L}\p{N}\s]+/gu, ' ').trim();
  }

  function containsAny(normalized, terms) {
    return terms.some(term => normalized.includes(normalizeText(term)));
  }

  function isGrowthOutlookQuery(text) {
    return containsAny(normalizeText(text), [
      'growth', 'appreciation', 'future', 'investment', 'scope', 'roi', 'return', 'returns',
      'demand', 'development', 'develop', 'trend', 'after 2 years', 'next 2 years', 'after two years'
    ]);
  }

  function getGrowthOutlookReply(text) {
    const normalized = normalizeText(text);
    const location = ['saravanampatti', 'keeranatham', 'ganapathy', 'peelamedu', 'singanallur', 'sulur', 'coimbatore']
      .find(place => normalized.includes(place));
    const displayLocation = location ? toTitleCase(location) : 'this area';
    const locationMatches = location
      ? PROPERTIES.filter(p => normalizeText(p.location).includes(location))
      : PROPERTIES;
    const approvedCount = locationMatches.filter(p => p.dtcp).length;
    const itDemand = normalized.includes('saravanampatti') || normalized.includes('keeranatham') || locationMatches.some(p => normalizeText(p.location).includes('it park'));
    const signals = [];

    if (locationMatches.length) signals.push(`${locationMatches.length} matching listing signal${locationMatches.length === 1 ? '' : 's'}`);
    if (approvedCount) signals.push(`${approvedCount} DTCP/approved option${approvedCount === 1 ? '' : 's'}`);
    if (itDemand) signals.push('IT/employment-side demand');
    signals.push('road access, nearby facilities, and approval status');

    return `For ${displayLocation}, the next 2 years look positive if infrastructure and buyer demand continue improving. Key signals to check are ${signals.join(', ')}. This is a real-estate outlook, not a guaranteed price prediction. Before finalizing, compare approved properties and schedule a site visit.`;
  }

  function toTitleCase(value) {
    return value.split(' ').filter(Boolean).map(word => word.charAt(0).toUpperCase() + word.slice(1)).join(' ');
  }

  function matchProperties(text) {
    const t = applyLocationAliases(normalizeText(text));
    const requestedType = getRequestedPropertyType(t);
    return PROPERTIES.filter(p => {
      if (!matchesRequestedPropertyType(p, requestedType)) return false;
      const combined = normalizeText(`${p.title} ${p.location} ${p.category || ''} ${p.propertyType || ''}`);
      const words = t.split(/\s+/).filter(w => w.length > 3);
      return words.some(w => combined.includes(w) || hasFuzzyTokenMatch(w, combined)) || (t.includes('dtcp') && p.dtcp) || (t.includes('all') || t.includes('available') || t.includes('list'));
    }).slice(0, 5);
  }

  function applyLocationAliases(normalizedText) {
    let result = normalizedText;
    Object.entries(LOCATION_ALIASES).forEach(([canonical, aliases]) => {
      aliases.forEach(alias => {
        const pattern = new RegExp(`\\b${escapeRegex(normalizeText(alias))}\\b`, 'gi');
        result = result.replace(pattern, normalizeText(canonical));
      });
    });
    return result;
  }

  function hasFuzzyTokenMatch(queryTerm, searchableText) {
    if (queryTerm.length < 5) return false;
    return searchableText.split(/\s+/).some(token => isSimilarToken(queryTerm, token));
  }

  function isSimilarToken(queryTerm, targetTerm) {
    if (queryTerm === targetTerm) return true;
    if (queryTerm.length < 5 || targetTerm.length < 5) return false;
    const distance = levenshteinDistance(queryTerm, targetTerm);
    const maxLength = Math.max(queryTerm.length, targetTerm.length);
    const allowedDistance = maxLength <= 7 ? 1 : 2;
    return distance <= allowedDistance || (1 - distance / maxLength) >= 0.78;
  }

  function levenshteinDistance(source, target) {
    const previous = Array.from({ length: target.length + 1 }, (_, index) => index);
    const current = new Array(target.length + 1);

    for (let i = 1; i <= source.length; i++) {
      current[0] = i;
      for (let j = 1; j <= target.length; j++) {
        const cost = source[i - 1] === target[j - 1] ? 0 : 1;
        current[j] = Math.min(current[j - 1] + 1, previous[j] + 1, previous[j - 1] + cost);
      }
      for (let j = 0; j <= target.length; j++) previous[j] = current[j];
    }

    return previous[target.length];
  }

  function escapeRegex(value) {
    return value.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
  }

  function getRequestedPropertyType(normalizedText) {
    if (containsAny(normalizedText, ['plot', 'plots', 'land', 'site', 'residential land', 'residential plot'])) return 'plot';
    if (containsAny(normalizedText, ['villa', 'villas'])) return 'villa';
    if (containsAny(normalizedText, ['house', 'houses', 'home', 'independent house'])) return 'house';
    if (containsAny(normalizedText, ['apartment', 'apartments', 'flat', 'flats'])) return 'apartment';
    if (containsAny(normalizedText, ['commercial', 'office', 'shop', 'showroom', 'warehouse', 'godown'])) return 'commercial';
    return 'any';
  }

  function matchesRequestedPropertyType(property, requestedType) {
    if (requestedType === 'any') return true;
    const combined = normalizeText(`${property.title || ''} ${property.type || ''} ${property.category || ''} ${property.propertyType || ''}`);
    if (requestedType === 'plot') return containsAny(combined, ['plot', 'land', 'site']);
    if (requestedType === 'villa') return combined.includes('villa');
    if (requestedType === 'house') return containsAny(combined, ['house', 'home']);
    if (requestedType === 'apartment') return containsAny(combined, ['apartment', 'flat']);
    if (requestedType === 'commercial') return containsAny(combined, ['commercial', 'office', 'shop', 'showroom', 'warehouse', 'godown']);
    return true;
  }

  function getPropertyListUrl(text) {
    const query = new URLSearchParams({ aiQuery: applyLocationAliases(normalizeText(text)) });
    return `/properties?${query.toString()}`;
  }

  function appendUserMessage(text) {
    const div = document.createElement('div');
    div.className = 'chat-msg user';
    div.innerHTML = `
      <div class="msg-avatar"><i class="fas fa-user"></i></div>
      <div class="msg-bubble">
        <p>${escHtml(text)}</p>
        <span class="msg-time">${getTime()}</span>
      </div>`;
    msgBox.appendChild(div);
    scrollBottom();
  }

  function appendBotMessage(text, properties, moreUrl) {
    const div = document.createElement('div');
    div.className = 'chat-msg bot';

    let formatted = escHtml(text).split('\n').map(line => {
      if (line.trim()) return `<p>${line}</p>`;
      return '';
    }).join('');

    let propCards = '';
    if (properties && properties.length) {
      propCards = properties.map(p => `
        <div class="chat-property-card">
          <strong>${escHtml(p.title || 'Property')}</strong>
          <span>${escHtml(p.location || '')}</span>
          <span class="chat-prop-price">${escHtml([p.price, p.size].filter(Boolean).join(' · '))}</span>
          ${p.approval || p.dtcp ? `<span style="color:#22c55e;font-size:0.75rem">${escHtml(p.approval || 'Approved')}</span>` : ''}
          ${p.description ? `<span>${escHtml(p.description)}</span>` : ''}
          <div class="chat-card-actions">
            <a href="${escAttr(p.detailUrl || '/properties')}" target="_blank" rel="noopener">View Details</a>
            <a href="${escAttr(p.contactUrl || p.detailUrl || '/contact')}" target="_blank" rel="noopener">Contact Owner</a>
            <a href="${escAttr(p.visitUrl || p.detailUrl || '/contact')}" target="_blank" rel="noopener">Schedule Site Visit</a>
          </div>
        </div>`).join('');
    }

    const moreLink = moreUrl
      ? `<a class="chat-more-results" href="${escAttr(moreUrl)}" target="_blank" rel="noopener">View more properties</a>`
      : '';

    div.innerHTML = `
      <div class="msg-avatar"><i class="fas fa-robot"></i></div>
      <div class="msg-bubble">
        ${formatted}
        ${propCards}
        ${moreLink}
        <span class="msg-time">${getTime()}</span>
      </div>`;
    msgBox.appendChild(div);
    scrollBottom();
  }

  function setTyping(show) {
    isTyping = show;
    sendBtn.disabled = show;
    typingEl.style.display = show ? 'flex' : 'none';
    statusEl.textContent = show ? 'Typing...' : 'Online • Powered by STM AI';
    if (show) scrollBottom();
  }

  function scrollBottom() {
    setTimeout(() => msgBox.scrollTop = msgBox.scrollHeight, 50);
  }

  function getTime() {
    return new Date().toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
  }

  function escHtml(str) {
    return String(str || '').replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;').replace(/"/g,'&quot;');
  }

  function escAttr(str) {
    return escHtml(str).replace(/'/g,'&#39;');
  }
})();
