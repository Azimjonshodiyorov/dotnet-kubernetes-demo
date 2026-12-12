BEGIN;
CREATE EXTENSION IF NOT EXISTS pg_trgm;
CREATE INDEX IF NOT EXISTS ix_schools_name_trgm ON schools USING gin (name gin_trgm_ops);
CREATE INDEX IF NOT EXISTS ix_schools_region_trgm ON schools USING gin (region gin_trgm_ops);
CREATE INDEX IF NOT EXISTS ix_schools_order ON schools (name, id);
COMMIT;
