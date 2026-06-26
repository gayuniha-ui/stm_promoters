"""Semantic property search backed by PostgreSQL and pgvector."""

import hashlib
import logging
import os
from functools import lru_cache
from typing import Any

import psycopg
from fastapi import APIRouter, HTTPException
from pgvector.psycopg import register_vector
from pydantic import BaseModel, Field
from fastembed import TextEmbedding


router = APIRouter(prefix="/api/semantic", tags=["semantic-search"])
logger = logging.getLogger(__name__)
EMBEDDING_MODEL = os.getenv("EMBEDDING_MODEL", "BAAI/bge-small-en-v1.5")
EMBEDDING_DIMENSIONS = int(os.getenv("EMBEDDING_DIMENSIONS", "384"))


class SemanticSearchRequest(BaseModel):
    query: str = Field(min_length=2, max_length=250)
    limit: int = Field(default=48, ge=1, le=100)


class SemanticSearchResult(BaseModel):
    property_id: str
    score: float


class SemanticSearchResponse(BaseModel):
    query: str
    count: int
    results: list[SemanticSearchResult]


def _database_url() -> str:
    value = os.getenv("DATABASE_URL")
    if not value:
        raise RuntimeError("DATABASE_URL is required for semantic search")
    return value


@lru_cache(maxsize=1)
def _embedding_model() -> TextEmbedding:
    return TextEmbedding(model_name=EMBEDDING_MODEL)


def _embedding(text: str) -> list[float]:
    vector = next(iter(_embedding_model().embed([text])))
    return vector.tolist()


def _property_text(row: dict[str, Any]) -> str:
    values = [
        row.get("title"), row.get("propertytype"), row.get("adtype"),
        row.get("location"), row.get("address"), row.get("price"),
        row.get("bedrooms"), row.get("bathrooms"), row.get("facing"),
        row.get("approval"), row.get("availability"), row.get("amenities"),
        row.get("description"),
    ]
    return ". ".join(str(value).strip() for value in values if value)


def _ensure_schema(connection: psycopg.Connection) -> None:
    with connection.cursor() as cursor:
        cursor.execute("CREATE EXTENSION IF NOT EXISTS vector")
        cursor.execute(f"""
            CREATE TABLE IF NOT EXISTS property_embeddings (
                property_id uuid PRIMARY KEY REFERENCES postadsubmissions(id) ON DELETE CASCADE,
                content text NOT NULL,
                content_hash varchar(64) NOT NULL,
                embedding vector({EMBEDDING_DIMENSIONS}) NOT NULL,
                updated_at timestamptz NOT NULL DEFAULT now()
            )
        """)
        cursor.execute("""
            CREATE INDEX IF NOT EXISTS idx_property_embeddings_cosine
            ON property_embeddings USING hnsw (embedding vector_cosine_ops)
        """)
    connection.commit()


def _sync_approved_properties(connection: psycopg.Connection) -> None:
    connection.row_factory = psycopg.rows.dict_row
    with connection.cursor() as cursor:
        cursor.execute("""
            SELECT id, title, propertytype, adtype, location, address, price,
                   bedrooms, bathrooms, facing, approval, availability,
                   amenities, description
            FROM postadsubmissions
            WHERE status = 'Approved'
        """)
        properties = cursor.fetchall()
        cursor.execute("SELECT property_id, content_hash FROM property_embeddings")
        known_hashes = {str(row["property_id"]): row["content_hash"] for row in cursor.fetchall()}

        approved_ids: list[str] = []
        for property_row in properties:
            property_id = str(property_row["id"])
            approved_ids.append(property_id)
            content = _property_text(property_row)
            content_hash = hashlib.sha256(content.encode("utf-8")).hexdigest()
            if known_hashes.get(property_id) == content_hash:
                continue
            cursor.execute("""
                INSERT INTO property_embeddings
                    (property_id, content, content_hash, embedding, updated_at)
                VALUES (%s, %s, %s, %s, now())
                ON CONFLICT (property_id) DO UPDATE SET
                    content = EXCLUDED.content,
                    content_hash = EXCLUDED.content_hash,
                    embedding = EXCLUDED.embedding,
                    updated_at = now()
            """, (property_id, content, content_hash, _embedding(content)))

        if approved_ids:
            cursor.execute(
                "DELETE FROM property_embeddings WHERE NOT (property_id = ANY(%s::uuid[]))",
                (approved_ids,),
            )
        else:
            cursor.execute("DELETE FROM property_embeddings")
    connection.commit()


def search_properties(query: str, limit: int) -> list[SemanticSearchResult]:
    with psycopg.connect(_database_url()) as connection:
        _ensure_schema(connection)
        register_vector(connection)
        _sync_approved_properties(connection)
        query_vector = _embedding(query)
        with connection.cursor() as cursor:
            cursor.execute("""
                SELECT property_id, 1 - (embedding <=> %s::vector) AS score
                FROM property_embeddings
                ORDER BY embedding <=> %s::vector
                LIMIT %s
            """, (str(query_vector), str(query_vector), limit))
            return [
                SemanticSearchResult(property_id=str(row["property_id"]), score=max(0.0, float(row["score"])))
                for row in cursor.fetchall()
            ]


@router.post("/properties", response_model=SemanticSearchResponse)
def semantic_property_search(request: SemanticSearchRequest) -> SemanticSearchResponse:
    query = request.query.strip()
    try:
        results = search_properties(query, request.limit)
    except Exception as exc:
        logger.exception("Semantic property search failed")
        raise HTTPException(status_code=503, detail="Semantic search is temporarily unavailable") from exc
    return SemanticSearchResponse(query=query, count=len(results), results=results)


@router.get("/health")
def semantic_search_health() -> dict[str, str]:
    return {"status": "ok", "model": EMBEDDING_MODEL, "dimensions": str(EMBEDDING_DIMENSIONS)}
