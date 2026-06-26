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

#### Vector semantic property search

The property-list AI search calls FastAPI at `POST /api/semantic/properties`. It uses
`BAAI/bge-small-en-v1.5` embeddings through FastEmbed and stores vectors in PostgreSQL
with the `pgvector` extension.

```powershell
cd backend-python
pip install -r requirements.txt
$env:DATABASE_URL="postgresql://USER:PASSWORD@HOST:5432/DATABASE"
.\start_semantic_api.ps1
```

Install the PostgreSQL `pgvector` extension on the database server, then run
`backend-sql/create_pgvector_setup.sql` once with a PostgreSQL role allowed to create
extensions. The API incrementally refreshes vectors when approved property content
changes. The embedding model is downloaded and cached on the first semantic request.

For local development or hosting, copy `.env.example` to `.env`, fill real values,
and keep `.env` out of Git. ASP.NET Core can read values from environment variables
such as `ConnectionStrings__DefaultConnection`, `AdminPanel__Password`, and
`SemanticSearch__BaseUrl`. The FastAPI semantic service reads `DATABASE_URL`,
`SEMANTIC_HOST`, `SEMANTIC_PORT`, `EMBEDDING_MODEL`, and `EMBEDDING_DIMENSIONS`.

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

- Use a VPS for the ASP.NET Core app, FastAPI service, PostgreSQL, and pgvector.
- Store secrets in environment variables or a server-only `.env` file, not in Git.
- Keep FastAPI private on `127.0.0.1:8000` when Nginx and ASP.NET run on the same VPS.
- Run ASP.NET Core and FastAPI as separate services with systemd, Docker Compose, or
  your hosting provider's process manager.

---

© STM Promoters, Coimbatore. Developed by BMO SOFTWARE.
