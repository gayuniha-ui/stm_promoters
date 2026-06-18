# STM Promoters - Real Estate Website

A full-featured real estate website for STM Promoters, Coimbatore.
Built with HTML/CSS/JS frontend, Node.js (Express) backend, and Python (FastAPI) backend.

---

## Project Structure

```
stm-promoters/
├── frontend/               # Static HTML/CSS/JS website
│   ├── index.html          # Home page
│   ├── property-list.html  # All property listings
│   ├── post-free-ad.html   # Post a property ad
│   ├── contact.html        # Contact us page
│   ├── property-detail.html# Property detail page
│   ├── css/
│   │   ├── style.css       # Main styles
│   │   └── responsive.css  # Mobile responsive styles
│   └── js/
│       └── main.js         # Frontend JavaScript
│
├── backend-node/           # Node.js + Express API
│   ├── server.js           # Main server entry point
│   ├── package.json
│   └── routes/
│       ├── contact.js      # Contact/enquiry endpoints
│       └── properties.js   # Property CRUD endpoints
│
└── backend-python/         # Python FastAPI (alternative/microservice)
    ├── main.py             # FastAPI application
    └── requirements.txt
```

---

## Setup & Run

### Option 1: Node.js Server (Recommended)

```bash
cd backend-node
npm install
npm start
# Runs on http://localhost:3000
# Frontend served at http://localhost:3000
# API at http://localhost:3000/api/
```

For development with auto-reload:
```bash
npm run dev
```

### Option 2: Python FastAPI

```bash
cd backend-python
pip install -r requirements.txt
uvicorn main:app --reload --port 8000
# API at http://localhost:8000
# Swagger docs at http://localhost:8000/docs
```

### Option 3: Frontend Only (No backend)
Just open `frontend/index.html` directly in any browser.

---

## API Endpoints

### Node.js (port 3000) / Python (port 8000)

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | /api/properties | Get all properties |
| GET | /api/properties?type=Sell | Filter by type |
| GET | /api/properties?location=Saravanampatti | Filter by location |
| GET | /api/properties/:id | Get single property |
| POST | /api/properties | Submit a new property listing |
| POST | /api/contact | Submit an enquiry |
| GET | /api/contact | Get all enquiries (admin) |

---

## Pages

| Page | URL | Description |
|------|-----|-------------|
| Home | /index.html | Main landing page with hero, listings, services |
| Property List | /property-list.html | All listings with filter |
| Post Free Ad | /post-free-ad.html | Submit a property for listing |
| Contact | /contact.html | Contact form and details |
| Property Detail | /property-detail.html?id=1 | Individual property page |

---

## Technologies

- **Frontend**: HTML5, CSS3, Vanilla JavaScript, Font Awesome, Google Fonts
- **Backend (Node.js)**: Express.js, CORS
- **Backend (Python)**: FastAPI, Uvicorn, Pydantic
- **Responsive**: Mobile-first CSS with media queries
- **Animations**: CSS transitions + Intersection Observer API

---

## Deployment

- Deploy Node.js backend to: Render, Railway, Heroku, or VPS
- Deploy Python backend to: Render, Railway, or alongside Node.js
- Deploy frontend to: Netlify, Vercel, or serve via Node.js static files

---

© STM Promoters, Coimbatore. Developed by STM AI Solutions.
