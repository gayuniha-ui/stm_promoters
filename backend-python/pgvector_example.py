"""
Minimal example: store and search embeddings in Postgres using pgvector.
Requires: pip install psycopg2-binary pgvector

Set `DATABASE_URL` environment variable to your Postgres DSN, e.g.
export DATABASE_URL="postgresql://user:pass@localhost:5432/dbname"

Replace `get_embedding(text)` with your embedding provider (OpenAI, sentence-transformers, etc.).
"""
import os
import json
import psycopg2
from pgvector.psycopg2 import register_vector


def get_embedding(text):
    # TODO: replace with real embedding function
    # Return a list/tuple of floats with length matching DB dimension (e.g. 1536)
    # This is a dummy small vector for example only
    return [0.01] * 1536


def main():
    dsn = os.environ.get('DATABASE_URL')
    if not dsn:
        raise RuntimeError('Set DATABASE_URL environment variable')

    conn = psycopg2.connect(dsn)
    register_vector(conn)
    cur = conn.cursor()

    # Insert an example embedding
    text = '3BHK villa with garden and parking'
    emb = get_embedding(text)
    metadata = {'source': 'post-ad', 'title': '3BHK villa'}

    cur.execute(
        "INSERT INTO embeddings (reference_id, content, embedding, metadata) VALUES (%s, %s, %s, %s) RETURNING id",
        (None, text, emb, json.dumps(metadata))
    )
    new_id = cur.fetchone()[0]
    conn.commit()
    print('Inserted id=', new_id)

    # Search by nearest neighbor
    q = 'villa with parking'
    q_emb = get_embedding(q)

    cur.execute(
        "SELECT id, content, metadata, embedding <-> %s AS distance FROM embeddings ORDER BY embedding <-> %s LIMIT 5",
        (q_emb, q_emb)
    )
    rows = cur.fetchall()
    for r in rows:
        print(r)

    cur.close()
    conn.close()


if __name__ == '__main__':
    main()
