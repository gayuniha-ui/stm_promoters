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
        <a href="/Home/PropertyDetail?id=${p.id}" class="btn-details">See Details</a>
      </div>
    </div>
  `).join('');
}

if (document.getElementById('properties-grid')) {
  renderProperties(properties, 'properties-grid', 5);
}

const detailContainer = document.getElementById('property-detail');
if (detailContainer) {
  const query = new URLSearchParams(window.location.search);
  const propertyId = Number(query.get('id')) || 1;
  const property = properties.find((item) => item.id === propertyId) || properties[0];

  detailContainer.innerHTML = `
    <div class="detail-hero">
      <i class="fas fa-building"></i>
    </div>
    <div class="detail-body">
      <span class="property-badge">${property.badge}</span>
      <h1>${property.title}</h1>
      <p class="detail-location"><i class="fas fa-map-marker-alt"></i> ${property.location}</p>
      <div class="detail-price">${property.price}</div>
      <div class="detail-meta"><i class="fas fa-expand-arrows-alt"></i> ${property.size}</div>
      <hr class="detail-hr" />
      <h3>Property Overview</h3>
      <p>Perfect for investors and families looking for a premium parcel in a rapidly growing part of Coimbatore. The location offers close access to schools, hospitals, shopping centers, and the main road network.</p>
      <h3>Highlights</h3>
      <p>✓ DTCP-friendly location<br />✓ Easy road access<br />✓ Near schools, hospitals, malls<br />✓ Strong investment potential</p>
    </div>
  `;
}

// ===== POST AD FORM =====
const postAdForm = document.getElementById('post-ad-form');
const propertyImages = document.getElementById('propertyImages');
const imagePreviewGrid = document.getElementById('imagePreviewGrid');
const adTypeSelect = document.getElementById('adType');
const propertyTypeSelect = document.getElementById('propertyType');
const priceLabel = document.getElementById('priceLabel');
const priceInput = document.getElementById('priceInput');
const listingTitle = document.getElementById('listingTitle');
const landAreaLabel = document.getElementById('landAreaLabel');
const landAreaInput = document.getElementById('landAreaInput');
const landAreaUnit = document.getElementById('landAreaUnit');
const builtupAreaInput = document.getElementById('builtupAreaInput');
const facingSelect = document.getElementById('facingSelect');
const phoneInput = document.getElementById('phoneInput');
const emailInput = document.getElementById('emailInput');
const phoneError = document.getElementById('phoneError');
const emailError = document.getElementById('emailError');

const phonePattern = /^(\+91[-\s]?)?[0-9]{10}$/;
const emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

function getStoredUser() {
  try {
    const raw = localStorage.getItem('stm_user');
    return raw ? JSON.parse(raw) : null;
  } catch {
    return null;
  }
}

function requireAuthForCurrentPage() {
  if (!postAdForm) return true;
  const token = localStorage.getItem('stm_access_token');
  if (token) return true;
  window.location.href = `/signin?returnUrl=${encodeURIComponent(window.location.pathname)}`;
  return false;
}

function autofillPostAdUser() {
  if (!postAdForm) return;
  const user = getStoredUser();
  if (!user) return;

  const name = postAdForm.querySelector('[name="name"]');
  const phone = postAdForm.querySelector('[name="phone"]');
  const email = postAdForm.querySelector('[name="email"]');
  if (name && !name.value) name.value = user.name || '';
  if (phone && !phone.value) phone.value = user.mobileNumber || '';
  if (email && !email.value) email.value = user.email || '';
}

function validatePhoneNumber(value) {
  return phonePattern.test(value.trim());
}

function validateEmailAddress(value) {
  return value.trim() === '' || emailPattern.test(value.trim());
}

function showFieldError(element, message) {
  if (!element) return;
  if (message) {
    element.textContent = message;
    element.style.display = 'block';
  } else {
    element.textContent = '';
    element.style.display = 'none';
  }
}

// Initialize live validation and quick debug logging once DOM is ready
document.addEventListener('DOMContentLoaded', () => {
  requireAuthForCurrentPage();
  autofillPostAdUser();

  try {
    console.log('PostAd validation init', { phoneInput, phoneError, emailInput, emailError });
  } catch (e) {
    console.log('PostAd validation init: elements not available yet');
  }

  if (phoneInput) {
    phoneInput.addEventListener('input', () => {
      if (!validatePhoneNumber(phoneInput.value)) {
        showFieldError(phoneError, 'Please enter a valid 10-digit phone number or a +91 number.');
        phoneInput.setAttribute('aria-invalid', 'true');
      } else {
        showFieldError(phoneError, '');
        phoneInput.removeAttribute('aria-invalid');
      }
    });
  }

  if (emailInput) {
    emailInput.addEventListener('input', () => {
      if (!validateEmailAddress(emailInput.value)) {
        showFieldError(emailError, 'Please enter a valid email address, for example name@example.com.');
        emailInput.setAttribute('aria-invalid', 'true');
      } else {
        showFieldError(emailError, '');
        emailInput.removeAttribute('aria-invalid');
      }
    });
  }

  // --- Simple client-side translations (English <-> Tamil) ---
  const i18nElements = Array.from(document.querySelectorAll('[data-i18n-key]'));
  const originalText = {};
  i18nElements.forEach((el) => { originalText[el.getAttribute('data-i18n-key')] = el.textContent.trim(); });

  const translations = {
    ta: {
      pageTitle: 'இலவச விளம்பரம் பதிவேற்றவும்',
      submitProperty: 'உங்கள் சொத்தை சமர்ப்பிக்கவும்',
      ownerInfoTitle: 'உரிமையாளர் தகவல்',
      labelYourName: 'உங்கள் பெயர் *',
      labelPhoneNumber: 'தொலைபேசி எண் *',
      labelEmailAddress: 'மின்னஞ்சல் முகவரி',
      labelOwnerType: 'உரிமையாளர் வகை',
      propertyBasics: 'சொத்து அடிப்படை விவரங்கள்',
      labelListingTitle: 'பட்டியலின் தலைப்பு *',
      priceLabel: 'எதிர்பார்க்கப்படும் விலை *',
      labelLocation: 'இடம் *',
      labelAddress: 'முகவரி / நெருங்கிய இடம்',
      landAreaLabel: 'நிலம் / பிளாட் பரப்பளவு *',
      builtupAreaLabel: 'அடைவு பரப்பளவு',
      descriptionLabel: 'சொத்து விளக்கம் *',
      privacyNotice: 'உங்கள் தனிப்பட்ட தகவல்கள் எங்களுடன் பாதுகாப்பாக உள்ளன. நாங்கள் சொத்து உரிமையாளர்கள், கட்டுபவர்கள்/ப்ரோமோட்டர்கள், மற்றும் முகவர்களை ஸ்பாம் அழைப்புகள், தவறான விசாரணைகள் மற்றும் தேவையற்ற தொடர்புகளைத் தடுக்கும் வகையில் பாதுகாக்கிறோம். STM Promoters உண்மையான வாங்குபவர்கள் மற்றும் விற்பனையாளர்களை இணைத்து வேகமான, சீரான மற்றும் மனஅழுத்தமில்லா பரிவர்த்தனை அனுபவத்தை வழங்க உதவுகிறது.'
      ,
      labelBedrooms: 'படுக்கைகள்',
      labelBathrooms: 'குளியலறைகள்',
      labelFacing: 'முனை *',
      labelPropertyAge: 'சொத்தின் வயது',
      labelRoadWidth: 'சாலை அகலம்',
      labelAvailability: 'கிடைக்கும் நிலை',
      labelDeposit: 'டெபாசிட் / அட்வான்ஸ்',
      labelRentalPreference: 'வாடகை விருப்பம்',
      labelWaterSource: 'தண்ணீர் மூலம்',
      labelCurrentCropSoil: 'தற்போதைய பயிர் / மண்',
      labelSuitableFor: 'பயன்படுத்த ஏற்றது',
      labelPowerLoadParking: 'பவர் லோடு / பார்க்கிங்',
      approvalFacilitiesPhotos: 'அனுமதி, வசதிகள் மற்றும் புகைப்படங்கள்',
      labelApprovalType: 'அனுமதி வகை',
      labelUtilities: 'தண்ணீர் / மின்சாரம்',
      labelAmenities: 'அமெநிட்டீஸ் / முக்கிய அம்சங்கள்',
      labelPropertyImages: 'சொத்து படங்கள் (அதிகபட்சம் 5)',
      uploadHelp: 'JPG, PNG, மற்றும் WEBP படங்களை பதிவேற்றவும். அதிகபட்சம் 5 படங்கள்.',
      videosHomeTour: 'வீடியோக்கள் & வீட்டுப் பயணம்',
      labelYouTubeVideo: 'YouTube வீடியோ லிங்க்',
      labelInstagramVideo: 'Instagram வீடியோ / ரீல் லிங்க்',
      labelHomeTourAvailable: 'வீட்டு பயணம் கிடைப்பதா?',
      labelHomeTourNotes: 'வீட்டு பயண குறிப்புகள்',
      descriptionTitle: 'விவரம்',
      descriptionLabel: 'சொத்து விளக்கம் *',
      consentText: 'மேலுள்ள சொத்து விவரங்கள் சரியானவை என்பதை நான் உறுதிசெய்கிறேன் மற்றும் சரிபார்ப்பு కోసం STM Promoters என்னைத் தொடர்புகொள்ளலாம்.',
      submitButton: 'இலவச விளம்பரம் சமர்ப்பிக்கவும்',
      postSuccess: 'உங்கள் இலவச விளம்பரம் வெற்றிகரமாக சமர்ப்பிக்கப்பட்டது.',
      whyPostWithUs: 'எங்களுக்கு ஏன் இடுகையிட வேண்டும்?',
      captureImportant: 'ஒவ்வொரு முக்கிய சொத்து விவரத்தையும் பதிவு செய்க',
      captureParagraph: 'இந்தப் படிவத்தை நிலம், வீடு, வில்லா, அபார்ட்மெண்ட், வாடகை, வணிக, வேளாண்மை நிலம், வீட்டு தோட்டம், களஞ்சியம் மற்றும் கடை விளம்பரங்களுக்கு பயன்படுத்துங்கள்.',
      completeListingTitle: 'முழு பட்டியல்',
      completeListingSpan: 'உரிமையாளர், விலை, இடம், பரப்பு, அனுமதி, அமெநிட்டீஸ் மற்றும் படங்கள்',
      upTo5ImagesTitle: 'அதிகபட்சம் 5 படங்கள்',
      upTo5ImagesSpan: 'விரைவான வாங்குபவர் பதிலுக்காக தெளிவான சொத்து படங்களைச் சேர்க்கவும்',
      allPropertyTypesTitle: 'அனைத்து சொத்து வகைகள்',
      allPropertyTypesSpan: 'வசதிகள், வாடகை, வணிக மற்றும் வேளாண்மை விவரங்கள் ஆதரிக்கப்படும்'
    }
  };

  function setLanguage(lang) {
    if (lang === 'ta') {
      i18nElements.forEach((el) => {
        const key = el.getAttribute('data-i18n-key');
        if (translations.ta[key]) el.textContent = translations.ta[key];
      });
      const toggle = document.getElementById('langToggle');
      if (toggle) toggle.textContent = 'EN';
      localStorage.setItem('siteLang', 'ta');
    } else {
      i18nElements.forEach((el) => {
        const key = el.getAttribute('data-i18n-key');
        if (originalText[key] !== undefined) el.textContent = originalText[key];
      });
      const toggle = document.getElementById('langToggle');
      if (toggle) toggle.textContent = 'Tamil';
      localStorage.setItem('siteLang', 'en');
    }
  }

  const langToggle = document.getElementById('langToggle');
  if (langToggle) {
    langToggle.addEventListener('click', (ev) => {
      ev.preventDefault();
      const current = localStorage.getItem('siteLang') || 'en';
      setLanguage(current === 'en' ? 'ta' : 'en');
    });
  }

  // Apply saved language on load
  const savedLang = localStorage.getItem('siteLang') || 'en';
  if (savedLang === 'ta') setLanguage('ta');
});

function updatePostAdFields() {
  if (!adTypeSelect || !propertyTypeSelect) return;

  const adType = adTypeSelect.value;
  const category = propertyTypeSelect.value;
  const isRent = adType === 'Rent' || adType === 'Lease';
  const isBuy = adType === 'Buy' || adType === 'Looking to Buy';
  const isLand = category.includes('Land') || category.includes('Plot');
  const isAgriculture = category.includes('Agricultural') || category.includes('Farm');
  const isResidential = ['House', 'Villa', 'Apartment', 'Farm House'].includes(category);
  const isCommercial = category.includes('Commercial') || category.includes('Shop') || category.includes('Office') || category.includes('Warehouse');
  const isBuilding = isResidential || isCommercial;

  document.querySelectorAll('[data-ad-field="rent"]').forEach((field) => {
    field.classList.toggle('dynamic-hidden', !isRent);
  });
  document.querySelectorAll('[data-property-field="land"]').forEach((field) => {
    field.classList.remove('dynamic-hidden');
  });
  document.querySelectorAll('[data-property-field="building"]').forEach((field) => {
    field.classList.toggle('dynamic-hidden', !isBuilding);
  });
  document.querySelectorAll('[data-property-field="residential"]').forEach((field) => {
    field.classList.toggle('dynamic-hidden', !isResidential);
  });
  document.querySelectorAll('[data-property-field="agriculture"]').forEach((field) => {
    field.classList.toggle('dynamic-hidden', !isAgriculture);
  });
  document.querySelectorAll('[data-property-field="commercial"]').forEach((field) => {
    field.classList.toggle('dynamic-hidden', !isCommercial);
  });

  if (priceLabel && priceInput) {
    if (isRent) {
      priceLabel.textContent = adType === 'Lease' ? 'Lease Amount *' : 'Monthly Rent *';
      priceInput.placeholder = adType === 'Lease' ? 'e.g. Rs.8 Lakhs lease' : 'e.g. Rs.18,000/month';
    } else if (isBuy) {
      priceLabel.textContent = 'Budget Range *';
      priceInput.placeholder = 'e.g. Rs.50 Lakhs to Rs.75 Lakhs';
    } else {
      priceLabel.textContent = isLand || isAgriculture ? 'Expected Price *' : 'Expected Sale Price *';
      priceInput.placeholder = isLand || isAgriculture ? 'e.g. Rs.15 Lakhs per cent' : 'e.g. Rs.85 Lakhs';
    }
  }

  if (listingTitle) {
    if (isRent) listingTitle.placeholder = `e.g. ${category || 'House'} for rent near Saravanampatti`;
    else if (isBuy) listingTitle.placeholder = `e.g. Looking for ${category || 'property'} in Coimbatore`;
    else if (isAgriculture) listingTitle.placeholder = 'e.g. Agricultural land with borewell near Annur';
    else if (isLand) listingTitle.placeholder = 'e.g. DTCP plot near Saravanampatti';
    else listingTitle.placeholder = `e.g. ${category || 'Property'} for sale in Coimbatore`;
  }

  if (landAreaLabel && landAreaInput) {
    landAreaLabel.textContent = 'Land / Plot Area *';
    landAreaInput.placeholder = isAgriculture ? 'e.g. 2' : isBuilding ? 'e.g. 3' : 'e.g. 5.5';
    landAreaInput.required = true;
  }

  if (landAreaUnit) {
    landAreaUnit.value = isAgriculture ? 'Acre' : isBuilding ? 'Cent' : landAreaUnit.value;
  }

  if (builtupAreaInput) {
    builtupAreaInput.required = false;
  }

  if (facingSelect) {
    facingSelect.required = true;
  }
}

if (adTypeSelect && propertyTypeSelect) {
  adTypeSelect.addEventListener('change', updatePostAdFields);
  propertyTypeSelect.addEventListener('change', updatePostAdFields);
  updatePostAdFields();
}

let selectedPropertyImages = [];
let draggedImageIndex = null;

function showImageError(message) {
  if (!propertyImages) return;
  const existingError = propertyImages.parentElement.querySelector('.form-error');
  if (existingError) existingError.remove();
  if (!message) return;

  const error = document.createElement('div');
  error.className = 'form-error';
  error.textContent = message;
  propertyImages.parentElement.appendChild(error);
}

function syncImageInputFiles() {
  if (!propertyImages || typeof DataTransfer === 'undefined') return;
  const transfer = new DataTransfer();
  selectedPropertyImages.forEach((file) => transfer.items.add(file));
  propertyImages.files = transfer.files;
}

function optimizeImageFile(file) {
  return window.fitPropertyImageFile
    ? window.fitPropertyImageFile(file)
    : Promise.resolve(file);
}

function renderPropertyImageManager() {
  if (!imagePreviewGrid) return;
  imagePreviewGrid.innerHTML = '';

  selectedPropertyImages.forEach((file, index) => {
    const item = document.createElement('div');
    item.className = `image-preview-item${index === 0 ? ' is-primary' : ''}`;
    item.draggable = true;
    item.dataset.imageIndex = index;

    const reader = new FileReader();
    reader.onload = (event) => {
      item.innerHTML = `
        <img src="${event.target.result}" alt="Property image preview ${index + 1}" />
        <div class="image-preview-badge">${index === 0 ? 'Main image' : `Image ${index + 1}`}</div>
        <div class="image-preview-actions">
          <button type="button" data-image-action="first" data-image-index="${index}" ${index === 0 ? 'disabled' : ''}>First</button>
          <button type="button" data-image-action="left" data-image-index="${index}" ${index === 0 ? 'disabled' : ''}>‹</button>
          <button type="button" data-image-action="right" data-image-index="${index}" ${index === selectedPropertyImages.length - 1 ? 'disabled' : ''}>›</button>
          <button type="button" data-image-action="remove" data-image-index="${index}">Delete</button>
        </div>
      `;
      const badge = item.querySelector('.image-preview-badge');
      if (badge) badge.textContent = index === 0 ? 'Main display image' : `Image ${index + 1}`;
      const oldActions = item.querySelector('.image-preview-actions');
      if (oldActions) oldActions.remove();
      const deleteButton = document.createElement('button');
      deleteButton.type = 'button';
      deleteButton.className = 'image-delete-btn';
      deleteButton.dataset.imageAction = 'remove';
      deleteButton.dataset.imageIndex = index;
      deleteButton.setAttribute('aria-label', 'Delete image');
      deleteButton.textContent = 'x';
      const dragHint = document.createElement('div');
      dragHint.className = 'image-drag-hint';
      dragHint.textContent = 'Drag to reorder';
      item.appendChild(deleteButton);
      item.appendChild(dragHint);
    };
    reader.readAsDataURL(file);
    imagePreviewGrid.appendChild(item);
  });
}

async function updateManagedImages(filesToAdd) {
  const images = filesToAdd.filter((file) => file.type.startsWith('image/'));
  if (selectedPropertyImages.length + images.length > 5) {
    showImageError('You can keep only 5 images. Delete one image before adding another.');
    propertyImages.value = '';
    return;
  }

  showImageError('Preparing the main card image...');
  const hasPrimaryImage = selectedPropertyImages.length > 0;
  const optimizedImages = await Promise.all(images.map((file, index) =>
    !hasPrimaryImage && index === 0 ? optimizeImageFile(file) : Promise.resolve(file)
  ));
  selectedPropertyImages = selectedPropertyImages.concat(optimizedImages).slice(0, 5);
  showImageError('');
  syncImageInputFiles();
  renderPropertyImageManager();
}

if (propertyImages && imagePreviewGrid) {
  propertyImages.addEventListener('change', () => {
    updateManagedImages(Array.from(propertyImages.files || []));
  });

  imagePreviewGrid.addEventListener('click', (event) => {
    const button = event.target.closest('[data-image-action]');
    if (!button) return;

    const index = Number(button.dataset.imageIndex);
    const action = button.dataset.imageAction;
    if (!Number.isInteger(index) || index < 0 || index >= selectedPropertyImages.length) return;

    if (action === 'remove') {
      selectedPropertyImages.splice(index, 1);
    } else if (action === 'first') {
      const [file] = selectedPropertyImages.splice(index, 1);
      selectedPropertyImages.unshift(file);
    } else if (action === 'left' && index > 0) {
      [selectedPropertyImages[index - 1], selectedPropertyImages[index]] = [selectedPropertyImages[index], selectedPropertyImages[index - 1]];
    } else if (action === 'right' && index < selectedPropertyImages.length - 1) {
      [selectedPropertyImages[index + 1], selectedPropertyImages[index]] = [selectedPropertyImages[index], selectedPropertyImages[index + 1]];
    }

    syncImageInputFiles();
    renderPropertyImageManager();
    showImageError('');
  });

  imagePreviewGrid.addEventListener('dragstart', (event) => {
    const item = event.target.closest('.image-preview-item');
    if (!item) return;
    draggedImageIndex = Number(item.dataset.imageIndex);
    item.classList.add('is-dragging');
    event.dataTransfer.effectAllowed = 'move';
  });

  imagePreviewGrid.addEventListener('dragend', () => {
    draggedImageIndex = null;
    imagePreviewGrid.querySelectorAll('.image-preview-item').forEach((item) => {
      item.classList.remove('is-dragging', 'is-drop-target');
    });
  });

  imagePreviewGrid.addEventListener('dragover', (event) => {
    const item = event.target.closest('.image-preview-item');
    if (!item) return;
    event.preventDefault();
    item.classList.add('is-drop-target');
  });

  imagePreviewGrid.addEventListener('dragleave', (event) => {
    const item = event.target.closest('.image-preview-item');
    if (!item) return;
    item.classList.remove('is-drop-target');
  });

  imagePreviewGrid.addEventListener('drop', (event) => {
    const item = event.target.closest('.image-preview-item');
    if (!item) return;
    event.preventDefault();

    const dropIndex = Number(item.dataset.imageIndex);
    if (!Number.isInteger(draggedImageIndex) || !Number.isInteger(dropIndex) || draggedImageIndex === dropIndex) return;

    const [file] = selectedPropertyImages.splice(draggedImageIndex, 1);
    selectedPropertyImages.splice(dropIndex, 0, file);
    syncImageInputFiles();
    renderPropertyImageManager();
  });
}

if (postAdForm) {
  postAdForm.addEventListener('submit', async (event) => {
    event.preventDefault();

    let hasError = false;

    if (phoneInput && !validatePhoneNumber(phoneInput.value)) {
      showFieldError(phoneError, 'Please enter a valid 10-digit phone number or a +91 number.');
      phoneInput.setAttribute('aria-invalid', 'true');
      hasError = true;
    } else if (phoneInput) {
      showFieldError(phoneError, '');
      phoneInput.removeAttribute('aria-invalid');
    }

    if (emailInput && emailInput.value.trim() && !validateEmailAddress(emailInput.value)) {
      showFieldError(emailError, 'Please enter a valid email address, for example name@example.com.');
      emailInput.setAttribute('aria-invalid', 'true');
      hasError = true;
    } else if (emailInput) {
      showFieldError(emailError, '');
      emailInput.removeAttribute('aria-invalid');
    }

    if (hasError) return;

    const files = propertyImages ? Array.from(propertyImages.files || []) : [];
    if (files.length > 5) return;

    const success = document.getElementById('post-success');
    const formData = new FormData(postAdForm);
    const token = postAdForm.querySelector('input[name="__RequestVerificationToken"]')?.value;

    try {
      const response = await fetch(postAdForm.action, {
        method: 'POST',
        headers: {
          ...(token ? { 'RequestVerificationToken': token } : {}),
          ...(localStorage.getItem('stm_access_token') ? { 'Authorization': `Bearer ${localStorage.getItem('stm_access_token')}` } : {})
        },
        body: formData
      });

      const result = await response.json().catch(() => ({}));

      if (!response.ok) {
        if (response.status === 401) {
          window.location.href = `/signin?returnUrl=${encodeURIComponent(window.location.pathname)}`;
          return;
        }
        const message = result?.errors?.length ? result.errors.join(' ') : 'Unable to save your ad right now.';
        if (success) {
          success.textContent = message;
          success.style.display = 'block';
          success.style.color = '#b42318';
        }
        return;
      }

      if (success) {
        success.textContent = result?.message || 'Your free ad has been submitted successfully.';
        success.style.display = 'block';
        success.style.color = '#0f5132';
      }

      postAdForm.reset();
      selectedPropertyImages = [];
      if (imagePreviewGrid) imagePreviewGrid.innerHTML = '';
    } catch (error) {
      if (success) {
        success.textContent = 'Something went wrong. Please try again.';
        success.style.display = 'block';
        success.style.color = '#b42318';
      }
    }
  });
}

