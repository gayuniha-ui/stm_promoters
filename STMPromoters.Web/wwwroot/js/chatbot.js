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
    setTyping(true);

    try {
      const reply = await callAI(text);
      history.push({ role: 'assistant', content: reply });
      setTyping(false);
      const matched = matchProperties(text);
      appendBotMessage(reply, matched);
    } catch (_) {
      setTyping(false);
      appendBotMessage(getFallbackReply(text));
    }
  }

  async function callAI(userText) {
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
    throw new Error('AI unavailable');
  }

  function getFallbackReply(text) {
    const t = text.toLowerCase();
    if (t.match(/price|cost|rate|how much|lakhs/)) return 'Our plots range from ₹12.90 Lakhs to ₹22 Lakhs per cent depending on location. Saravanampatti and Keeranatham are most popular. Call +91 9442868876 for exact pricing!';
    if (t.match(/dtcp|approved/)) return 'Yes! We have multiple DTCP approved plots in Keeranatham Layout, Aditya College area, and Ganapathy. Want details on any specific area?';
    if (t.match(/contact|phone|call|number|email/)) return '📞 Phone: +91 9442868876\n📧 Email: stmpromoters@gmail.com\n📍 Address: Elango Street, Saravanampatti, Coimbatore-641035';
    if (t.match(/post|ad|sell|list/)) return 'You can post a free property ad on our website! Click the enquiry or contact section and our team will review your listing.';
    const matched = matchProperties(text);
    if (matched.length) return `I found ${matched.length} matching properties for you! Check the cards below. For more details, call us at +91 9442868876.`;
    return 'I am here to help you find the perfect property in Coimbatore!';
  }

  function matchProperties(text) {
    const t = text.toLowerCase();
    return PROPERTIES.filter(p => {
      const combined = (p.title + p.location).toLowerCase();
      const words = t.split(/\s+/).filter(w => w.length > 3);
      return words.some(w => combined.includes(w)) || (t.includes('dtcp') && p.dtcp) || (t.includes('all') || t.includes('available') || t.includes('list'));
    }).slice(0, 3);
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

  function appendBotMessage(text, properties) {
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
          <strong>${p.title}</strong>
          <span>📍 ${p.location}</span>
          <span class="chat-prop-price">${p.price} · ${p.size}</span>
          ${p.dtcp ? '<span style="color:#22c55e;font-size:0.75rem">✅ DTCP Approved</span>' : ''}
          <a href="/property-detail">View Details →</a>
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
    return str.replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;').replace(/"/g,'&quot;');
  }
})();
