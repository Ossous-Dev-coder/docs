CREATE EXTENSION IF NOT EXISTS vector;

CREATE TABLE IF NOT EXISTS document_chunks (
    document_id uuid NOT NULL,
    chunk_number integer NOT NULL,
    file_name text NOT NULL,
    content text NOT NULL,
    -- Keep the model alongside each vector so retrieval compares embeddings from the same model.
    embedding_model text NOT NULL,
    -- The configured embedding model must produce 768-dimensional vectors.
    embedding vector(768) NOT NULL,
    PRIMARY KEY (document_id, chunk_number)
);
