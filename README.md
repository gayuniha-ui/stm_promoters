# STM Promoters

Real estate website for STM Promoters, Coimbatore.

## Structure

```text
stm-promoters/
├── STMPromoters.Web/      # ASP.NET Core MVC website
│   ├── Controllers/       # Public and admin controllers
│   ├── Data/              # EF Core DbContext
│   ├── Models/            # View models and database models
│   ├── Utilities/         # Shared helpers
│   ├── Views/             # Razor views
│   └── wwwroot/           # CSS, JavaScript, favicon, static assets
├── backend-python/        # FastAPI semantic search service
├── backend-sql/           # PostgreSQL / pgvector setup scripts
├── .env.example           # Environment variable template
└── README.md
```

Generated folders such as `bin/`, `obj/`, `.build-check/`, virtual environments, and dependency folders are intentionally ignored.

## ASP.NET Core Website

```powershell
dotnet restore STMPromoters.Web\STMPromoters.Web.csproj
dotnet run --project STMPromoters.Web\STMPromoters.Web.csproj
```

Required configuration can be supplied through environment variables or a local `.env` file:

```text
ConnectionStrings__DefaultConnection=
AdminPanel__Username=
AdminPanel__Password=
SemanticSearch__BaseUrl=http://127.0.0.1:8000
Seo__SiteUrl=
```

## Semantic Search Service

The property-list AI search calls FastAPI at `POST /api/semantic/properties`.

```powershell
cd backend-python
pip install -r requirements.txt
$env:DATABASE_URL="postgresql://USER:PASSWORD@HOST:5432/DATABASE"
uvicorn main:app --reload --port 8000
```

Run `backend-sql/create_pgvector_setup.sql` once on PostgreSQL to enable pgvector and create the semantic index table.

## Validation

```powershell
dotnet build STMPromoters.Web\STMPromoters.Web.csproj
```
