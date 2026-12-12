CREATE TABLE IF NOT EXISTS school_catalog
(
    id UUID,
    region String
)
ENGINE = ReplacingMergeTree
ORDER BY id;
