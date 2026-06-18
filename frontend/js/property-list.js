// Property List Page JS
const API = '/api';
let currentPage = 1;
const params = new URLSearchParams(window.location.search);

// Pre-fill filters from URL
if (params.get('type')) document.getElementById('filterType').value = params.get('type');
if (params.get('category')) document.getElementById('filterCategory').value = params.get('category');
if (params.get('location')) document.getElementById('filterLocation').value = params.get('location');

async function loadProperties(page = 1) {
  const grid = document.getElementById('propertyGrid');
  const meta = document.getElementById('listMeta');
  grid.innerHTML = '<div class="loading-skeleton"></div><div class="loading-skeleton"></div><div class="loading-skeleton"></div>';

  const type = document.getElementById('filterType').value;
  const category = document.getElementById('filterCategory').value;
  const location = document.getElementById('filterLocation').value;
  const qp = new URLSearchParams({ type, category, location, page, limit: 9 });

  try {
    const res = await fetch(`${API}/properties?${qp}`);
    const data = await res.json();
    renderProperties(data, page);
  } catch {
    // Fallback
    const all = getFallbackProperties();
    renderProperties({ properties: all, total: all.length, page: 1, totalPages: 1 }, 1);
  }
}

function renderProperties(data, page) {
  const grid = document.getElementById('propertyGrid');
  const meta = document.getElementById('listMeta');

  if (!data.properties?.length) {
    grid.innerHTML = '<div style="grid-column:1/-1;text-align:center;padding:3rem;color:#6b7280"><i class="fas fa-search" style="font-size:2rem;opacity:0.3;display:block;margin-bottom:1rem"></i>No properties found. Try different filters.</div>';
    meta.textContent = 'No results found';
    document.getElementById('pagination').innerHTML = '';
    return;
  }

  grid.innerHTML = data.properties.map(p => buildPropertyCard(p)).join('');
  meta.textContent = `Showing ${((page-1)*9)+1}–${Math.min(page*9, data.total)} of ${data.total} properties`;
  renderPagination(data.totalPages, page);
}

function renderPagination(totalPages, current) {
  const pag = document.getElementById('pagination');
  if (totalPages <= 1) { pag.innerHTML = ''; return; }
  let html = '';
  if (current > 1) html += `<button class="page-btn" onclick="goToPage(${current-1})"><i class="fas fa-chevron-left"></i></button>`;
  for (let i = 1; i <= totalPages; i++) {
    if (i === 1 || i === totalPages || Math.abs(i - current) <= 2) {
      html += `<button class="page-btn ${i===current?'active':''}" onclick="goToPage(${i})">${i}</button>`;
    } else if (Math.abs(i - current) === 3) {
      html += `<span style="padding:0 0.25rem;align-self:center">…</span>`;
    }
  }
  if (current < totalPages) html += `<button class="page-btn" onclick="goToPage(${current+1})"><i class="fas fa-chevron-right"></i></button>`;
  pag.innerHTML = html;
}

window.goToPage = function(p) {
  currentPage = p;
  loadProperties(p);
  window.scrollTo({ top: 0, behavior: 'smooth' });
};

window.applyFilters = function() {
  currentPage = 1;
  loadProperties(1);
};

window.resetFilters = function() {
  document.getElementById('filterType').value = '';
  document.getElementById('filterCategory').value = '';
  document.getElementById('filterLocation').value = '';
  loadProperties(1);
};

function getFallbackProperties() {
  return [
    { id:'1', title:'5.5 Cents near Prozone Mall', location:'Prozone Mall, Saravanampatty', price:'₹15 Lakhs/Cent', negotiable:true, size:'5.50 cents', type:'Sell', category:'Land', image:'https://images.unsplash.com/photo-1500382017468-9049fed747ef?w=500&q=80', dtcp:true },
    { id:'2', title:'5.5 Cents near Keeranatham IT Park', location:'Keeranatham IT Park', price:'₹17 Lakhs per cent', negotiable:false, size:'5.50 cents', type:'Sell', category:'Land', image:'https://images.unsplash.com/photo-1558618666-fcd25c85cd64?w=500&q=80', dtcp:true },
    { id:'3', title:'DTCP Plots in Keeranatham Layout', location:'Keeranatham Layout', price:'₹12.90 Lakhs per cent', negotiable:true, size:'1-5 cents', type:'Sell', category:'Plot', image:'https://images.unsplash.com/photo-1512917774080-9991f1c4c750?w=500&q=80', dtcp:true },
    { id:'4', title:'3.25 Cents near Aditya College', location:'Aditya College, Sathy Road', price:'₹15 Lakhs per cent', negotiable:true, size:'3.25 cents', type:'Sell', category:'Land', image:'https://images.unsplash.com/photo-1448630360428-65456885c650?w=500&q=80', dtcp:true },
    { id:'5', title:'5.5 Cents near Chitra Nagar', location:'Chitra Nagar, Amman Kovil', price:'₹22 Lakhs per cent', negotiable:true, size:'5.50 cents', type:'Sell', category:'Land', image:'https://images.unsplash.com/photo-1570129477492-45c003edd2be?w=500&q=80', dtcp:false },
    { id:'6', title:'2BHK House for Rent', location:'Saravanampatti, Coimbatore', price:'₹12,000/month', negotiable:false, size:'950 sq ft', type:'Rent', category:'House', image:'https://images.unsplash.com/photo-1493809842364-78817add7ffb?w=500&q=80', dtcp:false },
    { id:'7', title:'Commercial Space – Gandhipuram', location:'Gandhipuram, Coimbatore', price:'₹35,000/month', negotiable:true, size:'1200 sq ft', type:'Rent', category:'Commercial', image:'https://images.unsplash.com/photo-1497366216548-37526070297c?w=500&q=80', dtcp:false },
    { id:'8', title:'10 Cents Agricultural Land', location:'Kinathukadavu, Coimbatore', price:'₹3 Lakhs per cent', negotiable:true, size:'10.00 cents', type:'Sell', category:'Agricultural', image:'https://images.unsplash.com/photo-1464226184884-fa280b87c399?w=500&q=80', dtcp:false },
    { id:'9', title:'3BHK Villa in Ganapathy', location:'Ganapathy, Coimbatore', price:'₹85 Lakhs', negotiable:true, size:'1800 sq ft', type:'Sell', category:'Villa', image:'https://images.unsplash.com/photo-1600596542815-ffad4c1539a9?w=500&q=80', dtcp:true },
  ];
}

loadProperties(1);
