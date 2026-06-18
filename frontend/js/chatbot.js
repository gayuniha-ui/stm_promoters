/* ===================================================
   STM Promoters - AI Chatbot (Claude-powered)
   Calls Node.js backend → /api/chat → Anthropic API
=================================================== */

(function () {
  /* ---- DOM refs ---- */
  const fab       = document.getElementById('chatbot-fab');
  const fabIcon   = document.getElementById('fab-icon');
  const fabBadge  = document.getElementById('fab-badge');
  const win       = document.getElementById('chatbot-window');
  const msgBox    = document.getElementById('chat-messages');
  const typingEl  = document.getElementById('chat-typing');
  const inputEl   = document.getElementById('chat-input');
  const sendBtn   = document.getElementById('chat-send');
  const closeBtn  = document.getElementById('chat-close');
  const clearBtn  = document.getElementById('chat-clear');
  const statusEl  = document.getElementById('chat-status');
  const suggsEl   = document.getElementById('chat-suggestions');

  let isOpen      = false;
  let isTyping    = false;
  let history     = [];   // [{role,content}]

  /* ---- Property knowledge base ---- */
  const PROPERTIES = [
    { id:1, title:"5.5 Cents near Prozone Mall", location:"Prozone Mall, Saravanampatty", price:"₹15 Lakhs/Cent (Negotiable)", size:"5.50 cents", type:"Sell", dtcp:true },
    { id:2, title:"5.5 Cents near Keeranatham IT Park", location:"Keeranatham IT Park", price:"₹17 Lakhs per cent", size:"5.50 cents", type:"Sell", dtcp:false },
    { id:3, title:"DTCP Approved Plots in Keeranatham Layout", location:"Keeranatham Layout", price:"₹12.90 Lakhs per cent", size:"1.00 cents", type:"Sell", dtcp:true },
    { id:4, title:"3.25 Cents near Aditya College", location:"Aditya College, Sathy Road", price:"₹15 Lakhs per cent", size:"3.25 cents", type:"Sell", dtcp:true },
    { id:5, title:"5.5 Cents near Chitra Nagar", location:"Chitra Nagar, Amman Kovil", price:"₹22 Lakhs per cent", size:"5.50 cents", type:"Sell", dtcp:false },
    { id:6, title:"Residential Plot at Ganapathy", location:"Ganapathy, Coimbatore", price:"₹18 Lakhs per cent", size:"3.00 cents", type:"Sell", dtcp:true }
  ];

  const SYSTEM_PROMPT = `You are the STM Promoters AI Assistant — a friendly, knowledgeable real estate chatbot for STM Promoters, a trusted property company in Coimbatore, Tamil Nadu, India.

COMPANY INFORMATION:
- Name: STM Promoters
- Location: Elango Street, Saravanampatti, Coimbatore, Tamil Nadu-641035
- Phone: +91 9442868876
- Email: stmpromoters@gmail.com
- Working Hours: Mon–Sat, 9 AM–6 PM
- Experience: 30+ years in real estate
- Stats: 1284 properties bought, 2354 properties sold

AVAILABLE PROPERTIES:
${PROPERTIES.map(p => `• [ID:${p.id}] ${p.title} | Location: ${p.location} | Price: ${p.price} | Size: ${p.size} | DTCP: ${p.dtcp ? 'Yes' : 'No'}`).join('\n')}

SERVICES:
- Buy / Sell / Rent land, plots, houses in Coimbatore
- DTCP approved plots
- Free property listing (Post Free Ad)
- Residential & commercial properties
- Transparent, efficient, accountable service

YOUR BEHAVIOR:
- Be warm, helpful, and concise
- Answer in 2–4 short paragraphs max
- When users ask about properties, mention relevant ones from the list above with prices
- For location queries, filter properties by area
- Always end with an offer to help further or suggest calling +91 9442868876
- Use Indian number formatting (Lakhs, Crores)
- Reply in English (or Tamil if user writes in Tamil)
- Do NOT make up properties not listed above
- Format responses cleanly — use bullet points when listing multiple items`;

  /* ---- Toggle open/close ---- */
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

  /* ---- Clear chat ---- */
  clearBtn.addEventListener('click', () => {
    history = [];
    msgBox.innerHTML = '';
    appendBotMessage("Chat cleared! 👋 How can I help you find your dream property in Coimbatore?");
    suggsEl.style.display = 'block';
  });

  /* ---- Suggestion buttons ---- */
  document.querySelectorAll('.suggest-btn').forEach(btn => {
    btn.addEventListener('click', () => {
      const q = btn.dataset.q;
      suggsEl.style.display = 'none';
      sendMessage(q);
    });
  });

  /* ---- Send on button click or Enter ---- */
  sendBtn.addEventListener('click', () => sendMessage());
  inputEl.addEventListener('keydown', (e) => {
    if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); sendMessage(); }
  });

  /* ---- Auto-resize textarea ---- */
  inputEl.addEventListener('input', () => {
    inputEl.style.height = 'auto';
    inputEl.style.height = Math.min(inputEl.scrollHeight, 110) + 'px';
  });

  /* ---- Main send function ---- */
  async function sendMessage(overrideText) {
    const text = (overrideText || inputEl.value).trim();
    if (!text || isTyping) return;

    inputEl.value = '';
    inputEl.style.height = 'auto';
    suggsEl.style.display = 'none';

    appendUserMessage(text);
    history.push({ role: 'user', content: text });

    setTyping(true);

    try {
      const reply = await callAI(text);
      history.push({ role: 'assistant', content: reply });
      setTyping(false);

      // Check if reply should show property cards
      const matched = matchProperties(text);
      appendBotMessage(reply, matched);
    } catch (err) {
      setTyping(false);
      appendBotMessage(getFallbackReply(text));
    }
  }

  /* ---- Call Claude AI via backend ---- */
  async function callAI(userText) {
    // Try backend API first
    try {
      const res = await fetch('/api/chat', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ message: userText, history: history.slice(-10) })
      });
      if (res.ok) {
        const data = await res.json();
        if (data.reply) return data.reply;
      }
    } catch (_) {}

    // Fallback: call Anthropic API directly from browser
    try {
      const res = await fetch('https://api.anthropic.com/v1/messages', {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          'anthropic-version': '2023-06-01',
          'anthropic-dangerous-direct-browser-access': 'true'
        },
        body: JSON.stringify({
          model: 'claude-sonnet-4-20250514',
          max_tokens: 600,
          system: SYSTEM_PROMPT,
          messages: [
            ...history.slice(-8).map(h => ({ role: h.role, content: h.content }))
          ]
        })
      });
      const data = await res.json();
      if (data.content && data.content[0]) return data.content[0].text;
    } catch (_) {}

    throw new Error('AI unavailable');
  }

  /* ---- Smart local fallback replies ---- */
  function getFallbackReply(text) {
    const t = text.toLowerCase();
    if (t.match(/price|cost|rate|how much|lakhs/)) return "Our plots range from ₹12.90 Lakhs to ₹22 Lakhs per cent depending on location. Saravanampatti and Keeranatham are most popular. Call +91 9442868876 for exact pricing!";
    if (t.match(/dtcp|approved/)) return "Yes! We have multiple DTCP approved plots in Keeranatham Layout, Aditya College area, and Ganapathy. These are legally verified and ready for construction. Want details on any specific area?";
    if (t.match(/contact|phone|call|number|email/)) return "📞 Phone: +91 9442868876\n📧 Email: stmpromoters@gmail.com\n📍 Address: Elango Street, Saravanampatti, Coimbatore-641035\n⏰ Hours: Mon–Sat, 9 AM–6 PM";
    if (t.match(/post|ad|sell|list/)) return "You can post a free property ad on our website! Click 'Post Free Ad' in the menu. Fill in your property details and our team will review and publish it. It's completely free! 🎉";
    if (t.match(/about|stm|promoter|company|experience/)) return "STM Promoters is one of Coimbatore's most trusted real estate agencies with 30+ years of experience. We've helped 1284 buyers and 2354 sellers. Our values: Transparency, Clarity, Efficiency & Accountability.";
    const matched = matchProperties(text);
    if (matched.length) return `I found ${matched.length} matching properties for you! Check the cards below. For more details, call us at +91 9442868876.`;
    return "I'm here to help you find the perfect property in Coimbatore! You can ask me about available plots, prices, DTCP approval, locations, or how to post a free ad. What would you like to know? 😊";
  }

  /* ---- Match properties from query ---- */
  function matchProperties(text) {
    const t = text.toLowerCase();
    return PROPERTIES.filter(p => {
      const combined = (p.title + p.location).toLowerCase();
      const words = t.split(/\s+/).filter(w => w.length > 3);
      return words.some(w => combined.includes(w)) ||
        (t.includes('dtcp') && p.dtcp) ||
        (t.includes('cheap') && p.price.includes('12')) ||
        (t.includes('all') || t.includes('available') || t.includes('list'));
    }).slice(0, 3);
  }

  /* ---- DOM helpers ---- */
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

  function appendBotMessage(text, properties) {
    const div = document.createElement('div');
    div.className = 'chat-msg bot';

    // Convert markdown-style bold and bullets
    let formatted = escHtml(text)
      .replace(/\*\*(.*?)\*\*/g, '<strong>$1</strong>')
      .replace(/\n•\s/g, '\n• ')
      .split('\n').map(line => {
        if (line.startsWith('•') || line.startsWith('-')) return `<li>${line.slice(1).trim()}</li>`;
        if (line.trim()) return `<p>${line}</p>`;
        return '';
      }).join('');

    // Wrap <li> in <ul>
    formatted = formatted.replace(/(<li>.*?<\/li>)+/gs, match => `<ul style="margin:6px 0 6px 16px;font-size:0.86rem">${match}</ul>`);

    let propCards = '';
    if (properties && properties.length) {
      propCards = properties.map(p => `
        <div class="chat-property-card">
          <strong>${p.title}</strong>
          <span>📍 ${p.location}</span>
          <span class="chat-prop-price">${p.price} · ${p.size}</span>
          ${p.dtcp ? '<span style="color:#22c55e;font-size:0.75rem">✅ DTCP Approved</span>' : ''}
          <a href="property-detail.html?id=${p.id}">View Details →</a>
        </div>`).join('');
    }

    div.innerHTML = `
      <div class="msg-avatar"><i class="fas fa-robot"></i></div>
      <div class="msg-bubble">
        ${formatted}
        ${propCards}
        <span class="msg-time">${getTime()}</span>
      </div>`;
    msgBox.appendChild(div);
    scrollBottom();
  }

  function setTyping(show) {
    isTyping = show;
    sendBtn.disabled = show;
    typingEl.style.display = show ? 'flex' : 'none';
    statusEl.textContent = show ? 'Typing...' : 'Online • Powered by Claude AI';
    if (show) scrollBottom();
  }

  function scrollBottom() {
    setTimeout(() => msgBox.scrollTop = msgBox.scrollHeight, 50);
  }

  function getTime() {
    return new Date().toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
  }

  function escHtml(str) {
    return str.replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;').replace(/"/g,'&quot;');
  }

})();
