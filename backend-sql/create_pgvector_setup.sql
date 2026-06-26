-- PostgreSQL + pgvector setup and examples
-- Run as a superuser or a role with CREATE EXTENSION privilege.

-- 1) Enable required extensions
CREATE EXTENSION IF NOT EXISTS "uuid-ossp";
CREATE EXTENSION IF NOT EXISTS vector;

-- 2) Create embeddings table (adjust dimension to your model, e.g. 1536 for OpenAI)
CREATE TABLE IF NOT EXISTS embeddings (
  id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
  reference_id UUID,
  content TEXT,
  embedding vector(1536),
  metadata JSONB,
  created_at timestamptz DEFAULT now()
);

-- 3) Create an index for fast ANN searches (IVFFlat). Tune `lists` for your dataset.
-- Use `vector_l2_ops` for L2 distance or `vector_cosine_ops` for cosine similarity.
CREATE INDEX IF NOT EXISTS idx_embeddings_embedding_l2 ON embeddings USING ivfflat (embedding vector_l2_ops) WITH (lists = 100);
-- For cosine similarity, create:
-- CREATE INDEX IF NOT EXISTS idx_embeddings_embedding_cosine ON embeddings USING ivfflat (embedding vector_cosine_ops) WITH (lists = 100);

-- 4) Example search (assumes you pass a query vector as a parameter)
-- ORDER BY embedding <-> query_vector  uses distance operator (smaller = better)
-- Example (psql):
-- PREPARE q(vector) AS SELECT id, reference_id, content, metadata FROM embeddings ORDER BY embedding <-> $1 LIMIT 10;
-- EXECUTE q('[0.1,0.2,...]'::vector);

-- Notes:
-- - Replace `1536` with the correct embedding dimension for your model.
-- - Before using ivfflat you should run `SELECT vector_build_index('embeddings','embedding')` if using some pgvector deployment helpers; otherwise the CREATE INDEX is sufficient.
-- - Adjust `lists` based on dataset size (larger datasets usually benefit from larger `lists`).

-- Dedicated semantic index used by backend-python/semantic_search.py.
-- BAAI/bge-small-en-v1.5 produces 384-dimensional embeddings.
CREATE TABLE IF NOT EXISTS property_embeddings (
  property_id UUID PRIMARY KEY REFERENCES postadsubmissions(id) ON DELETE CASCADE,
  content TEXT NOT NULL,
  content_hash VARCHAR(64) NOT NULL,
  embedding vector(384) NOT NULL,
  updated_at timestamptz NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_property_embeddings_cosine
ON property_embeddings USING hnsw (embedding vector_cosine_ops);
