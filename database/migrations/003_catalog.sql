BEGIN;
CREATE EXTENSION IF NOT EXISTS vector;
CREATE TABLE IF NOT EXISTS knowledge (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    question text UNIQUE NOT NULL CHECK (btrim(question) <> ''),
    answer text NOT NULL CHECK (btrim(answer) <> ''),
    tags text[] NOT NULL DEFAULT '{}',
    embedding vector(768)
);
CREATE INDEX IF NOT EXISTS knowledge_tags ON knowledge USING gin(tags);
CREATE INDEX IF NOT EXISTS knowledge_words ON knowledge USING gin(to_tsvector('simple',question));
CREATE INDEX IF NOT EXISTS knowledge_cosine ON knowledge USING hnsw(embedding vector_cosine_ops);

INSERT INTO knowledge(question,answer,tags) VALUES
('Maktab qo‘shish','Nom va hududni kiriting, so‘ng Qo‘shish tugmasini bosing.', ARRAY['catalog']),
('Hudud hisoboti','Hisobot Worker orqali yangilanadi. Yangi yozuv biroz kechikib ko‘rinishi mumkin.', ARRAY['analytics'])
ON CONFLICT (question) DO NOTHING;

-- Current catalog is append-only. A queue row survives worker crashes.
CREATE TABLE IF NOT EXISTS analytics_pending (
    school_id uuid PRIMARY KEY REFERENCES schools(id) ON DELETE CASCADE,
    queued_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS analytics_order ON analytics_pending(queued_at,school_id);
CREATE OR REPLACE FUNCTION enqueue_school() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    INSERT INTO analytics_pending(school_id) VALUES (NEW.id);
    RETURN NEW;
END $$;
CREATE OR REPLACE TRIGGER school_insert AFTER INSERT ON schools
FOR EACH ROW EXECUTE FUNCTION enqueue_school();
INSERT INTO analytics_pending(school_id) SELECT id FROM schools ON CONFLICT DO NOTHING;

CREATE INDEX IF NOT EXISTS processed_recent ON processed_events(processed_at DESC,id);
CREATE OR REPLACE VIEW catalog_notifications AS
SELECT id, payload->>'Name' AS name, payload->>'Region' AS region, processed_at
FROM processed_events WHERE payload ? 'Name';
COMMIT;
