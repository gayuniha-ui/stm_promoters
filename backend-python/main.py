"""FastAPI semantic search service for STM Promoters.

Run locally:
    uvicorn main:app --reload --port 8000
"""

from datetime import datetime, timezone

from fastapi import FastAPI
from fastapi.middleware.cors import CORSMiddleware

from semantic_search import router as semantic_search_router


app = FastAPI(
    title="STM Promoters Semantic Search API",
    version="1.0.0",
    description="Vector search service used by the ASP.NET Core property listings.",
)

app.add_middleware(
    CORSMiddleware,
    allow_origins=["http://localhost:5000", "https://localhost:5001"],
    allow_credentials=True,
    allow_methods=["GET", "POST"],
    allow_headers=["*"],
)

app.include_router(semantic_search_router)


@app.get("/")
def root() -> dict[str, str]:
    return {"service": "stm-promoters-semantic-search", "status": "ok"}


@app.get("/health")
def health() -> dict[str, str]:
    return {"status": "ok", "timestamp": datetime.now(timezone.utc).isoformat()}
