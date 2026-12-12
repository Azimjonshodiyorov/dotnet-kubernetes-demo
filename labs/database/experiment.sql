BEGIN;
CREATE SCHEMA enterprise_lab;
CREATE TABLE enterprise_lab.events (
 tenant_id int NOT NULL, created_on date NOT NULL, id bigint NOT NULL,
 PRIMARY KEY (tenant_id, created_on, id)
) PARTITION BY RANGE (created_on);
CREATE TABLE enterprise_lab.events_2026 PARTITION OF enterprise_lab.events
 FOR VALUES FROM ('2026-01-01') TO ('2027-01-01');
INSERT INTO enterprise_lab.events
SELECT i % 100, date '2026-01-01' + (i % 365), i FROM generate_series(1,100000) i;
ANALYZE enterprise_lab.events;
EXPLAIN (ANALYZE, BUFFERS) SELECT * FROM enterprise_lab.events
 WHERE created_on = date '2026-05-01';
CREATE INDEX ON enterprise_lab.events (created_on);
ANALYZE enterprise_lab.events;
EXPLAIN (ANALYZE, BUFFERS) SELECT * FROM enterprise_lab.events
 WHERE created_on = date '2026-05-01';
ROLLBACK;
