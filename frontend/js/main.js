// ===== HAMBURGER MENU =====
const hamburger = document.getElementById('hamburger');
const nav = document.getElementById('nav');
if (hamburger && nav) {
  hamburger.addEventListener('click', () => {
    hamburger.classList.toggle('active');
    nav.classList.toggle('open');
  });
  document.addEventListener('click', (e) => {
    if (!hamburger.contains(e.target) && !nav.contains(e.target)) {
      hamburger.classList.remove('active');
      nav.classList.remove('open');
    }
  });
}

// ===== STICKY HEADER =====
const header = document.getElementById('header');
if (header) {
  window.addEventListener('scroll', () => {
    header.classList.toggle('scrolled', window.scrollY > 50);
  });
}

// ===== PROPERTY DATA =====
const properties = [
  { id: 1, title: "5.5 Cents for sale near Prozone Mall", location: "Prozone Mall, Saravanampatty", price: "₹15 Lakhs/Cent (Negotiable)", size: "5.50 cents", badge: "Sell" },
  { id: 2, title: "5.5 Cents for sale near Keeranatham IT Park", location: "Keeranatham IT Park", price: "₹17 Lakhs per cent", size: "5.50 cents", badge: "Sell" },
  { id: 3, title: "DTCP Approved Plots for sale in Keeranatham Layout", location: "Keeranatham Layout", price: "₹12.90 Lakhs per cent", size: "1.00 cents", badge: "Sell" },
  { id: 4, title: "3.25 Cents for sale near Aditya College. DTCP Approved.", location: "Aditya College, Sathy Road", price: "₹15 Lakhs per cent", size: "3.25 cents", badge: "Sell" },
  { id: 5, title: "5.5 Cents for sale near Chitra Nagar", location: "Chitra Nagar, Amman Kovil", price: "₹22 Lakhs per cent (negotiable)", size: "5.50 cents", badge: "Sell" },
  { id: 6, title: "Residential Plot for Sale - Ganapathy Area", location: "Ganapathy, Coimbatore", price: "₹18 Lakhs per cent", size: "3.00 cents", badge: "Sell" }
];

// ===== RENDER PROPERTY CARDS =====
function renderProperties(list, containerId, limit) {
  const grid = document.getElementById(containerId);
  if (!grid) return;
  const items = limit ? list.slice(0, limit) : list;
  grid.innerHTML = items.map(p => `
    <div class="property-card" data-id="${p.id}">
      <div class="property-img">
        <i class="fas fa-home"></i>
        <span class="property-badge">${p.badge}</span>
      </div>
      <div class="property-body">
        <div class="property-location"><i class="fas fa-map-marker-alt"></i>${p.location}</div>
        <h5>${p.title}</h5>
        <div class="property-price">${p.price} / Price</div>
        <div class="property-meta"><i class="fas fa-expand-arrows-alt"></i>${p.size}</div>
        <a href="property-detail.html?id=${p.id}" class="btn-details">See Details</a>
      </div>
    </div>
  `).join('');
}

if (document.getElementById('properties-grid')) {
  renderProperties(properties, 'properties-grid', 5);
}
if (document.getElementById('all-properties-grid')) {
  renderProperties(properties, 'all-properties-grid');
}

// ===== FILTER =====
const filterBtn = document.getElementById('filter-btn');
if (filterBtn) {
  filterBtn.addEventListener('click', () => {
    const type = document.getElementById('filter-type')?.value || '';
    const location = document.getElementById('filter-location')?.value.toLowerCase() || '';
    const filtered = properties.filter(p => {
      const matchType = !type || p.badge.toLowerCase() === type.toLowerCase();
      const matchLoc = !location || p.location.toLowerCase().includes(location);
      return matchType && matchLoc;
    });
    renderProperties(filtered, 'all-properties-grid');
  });
}

// ===== CONTACT FORM =====
const contactForm = document.getElementById('contact-form');
if (contactForm) {
  contactForm.addEventListener('submit', async (e) => {
    e.preventDefault();
    const btn = contactForm.querySelector('.btn-submit');
    btn.textContent = 'Sending...';
    btn.disabled = true;
    const data = {
      name: contactForm.querySelector('[name=name]').value,
      email: contactForm.querySelector('[name=email]').value,
      phone: contactForm.querySelector('[name=phone]').value,
      message: contactForm.querySelector('[name=message]').value
    };
    try {
      const res = await fetch('/api/contact', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(data) });
      const json = await res.json();
      if (json.success) {
        document.getElementById('form-success').style.display = 'block';
        contactForm.reset();
      }
    } catch {
      alert('Submitted! We will contact you shortly.');
      document.getElementById('form-success').style.display = 'block';
      contactForm.reset();
    }
    btn.textContent = 'Send Message';
    btn.disabled = false;
  });
}

// ===== POST AD FORM =====
const postAdForm = document.getElementById('post-ad-form');
if (postAdForm) {
  postAdForm.addEventListener('submit', async (e) => {
    e.preventDefault();
    const btn = postAdForm.querySelector('.btn-submit');
    btn.textContent = 'Submitting...';
    btn.disabled = true;
    const data = Object.fromEntries(new FormData(postAdForm));
    try {
      await fetch('/api/properties', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(data) });
    } catch {}
    document.getElementById('post-success').style.display = 'block';
    postAdForm.reset();
    btn.textContent = 'Submit Ad';
    btn.disabled = false;
  });
}

// ===== SCROLL ANIMATIONS =====
const observer = new IntersectionObserver((entries) => {
  entries.forEach(e => { if (e.isIntersecting) { e.target.style.opacity = '1'; e.target.style.transform = 'translateY(0)'; } });
}, { threshold: 0.1 });

document.querySelectorAll('.property-card, .reason-card, .testimonial-card').forEach(el => {
  el.style.opacity = '0';
  el.style.transform = 'translateY(24px)';
  el.style.transition = 'opacity 0.5s ease, transform 0.5s ease';
  observer.observe(el);
});

// ===== PROPERTY DETAIL =====
const detailContainer = document.getElementById('property-detail');
if (detailContainer) {
  const params = new URLSearchParams(window.location.search);
  const id = parseInt(params.get('id'));
  const prop = properties.find(p => p.id === id);
  if (prop) {
    detailContainer.innerHTML = `
      <div class="detail-hero"><i class="fas fa-home"></i><span class="property-badge">${prop.badge}</span></div>
      <div class="detail-body">
        <h1>${prop.title}</h1>
        <p class="detail-location"><i class="fas fa-map-marker-alt"></i>${prop.location}</p>
        <div class="detail-price">${prop.price}</div>
        <div class="detail-meta"><i class="fas fa-expand-arrows-alt"></i> Area: ${prop.size}</div>
        <hr class="detail-hr"/>
        <h3>Property Description</h3>
        <p>This is a prime piece of land located in a highly sought-after area of Coimbatore. DTCP approved and ready for development. Good road access, close to major landmarks, schools, and transportation hubs.</p>
        <a href="contact.html" class="btn-primary" style="margin-top:24px;display:inline-block;">Enquire Now</a>
      </div>`;
  } else {
    detailContainer.innerHTML = '<p>Property not found.</p>';
  }
}

// ===== VIDEO PLAYLIST =====
function getYouTubeEmbedURL(url) {
  // Handle various YouTube URL formats
  try {
    let videoId = null;
    if (url.includes('youtu.be/')) {
      videoId = url.split('youtu.be/')[1].split('?')[0];
    } else if (url.includes('youtube.com/watch')) {
      const params = new URLSearchParams(url.split('?')[1]);
      videoId = params.get('v');
    } else if (url.includes('youtube.com/embed/')) {
      videoId = url.split('embed/')[1].split('?')[0];
    } else if (url.includes('youtube.com/shorts/')) {
      videoId = url.split('shorts/')[1].split('?')[0];
    }
    if (videoId) return `https://www.youtube.com/embed/${videoId}?rel=0&modestbranding=1&autoplay=1`;
    return null;
  } catch { return null; }
}

function switchVideo(src, title, desc) {
  const iframe = document.getElementById('main-video');
  const caption = document.querySelector('.video-caption');
  if (iframe) {
    // Add autoplay when switching
    iframe.src = src.includes('autoplay') ? src : src + '&autoplay=1';
  }
  if (caption && title) {
    caption.querySelector('h4').textContent = title;
    if (desc) caption.querySelector('p').textContent = desc;
  }
}

// Playlist click handlers
document.querySelectorAll('.playlist-item').forEach(item => {
  item.addEventListener('click', () => {
    document.querySelectorAll('.playlist-item').forEach(i => i.classList.remove('active'));
    item.classList.add('active');
    const src = item.dataset.src;
    const title = item.dataset.title;
    const desc = item.dataset.desc;
    switchVideo(src, title, desc);
  });
});

// Custom YouTube URL
const ytBtn = document.getElementById('yt-btn');
const ytInput = document.getElementById('yt-link');
if (ytBtn && ytInput) {
  ytBtn.addEventListener('click', () => {
    const url = ytInput.value.trim();
    if (!url) { ytInput.focus(); return; }
    const embedUrl = getYouTubeEmbedURL(url);
    if (embedUrl) {
      // Deselect all playlist items
      document.querySelectorAll('.playlist-item').forEach(i => i.classList.remove('active'));
      switchVideo(embedUrl, 'Custom Video', 'Playing your selected YouTube video');
      ytInput.value = '';
    } else {
      ytInput.style.borderColor = '#ef4444';
      ytInput.placeholder = '⚠ Invalid YouTube URL — try again';
      setTimeout(() => {
        ytInput.style.borderColor = '';
        ytInput.placeholder = 'Paste YouTube URL here...';
      }, 2500);
    }
  });

  // Allow pressing Enter
  ytInput.addEventListener('keydown', (e) => {
    if (e.key === 'Enter') ytBtn.click();
  });
}
