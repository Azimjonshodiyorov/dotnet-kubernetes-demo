-- Isolated lab: date must be included in partitioned unique key.
CREATE SCHEMA IF NOT EXISTS demo_ref;
CREATE TABLE IF NOT EXISTS demo_ref.event_history(
 id uuid NOT NULL DEFAULT gen_random_uuid(),
 event_date date NOT NULL,
 payload jsonb NOT NULL,
 PRIMARY KEY(event_date,id)
) PARTITION BY RANGE(event_date);
CREATE TABLE IF NOT EXISTS demo_ref.event_history_2026 PARTITION OF demo_ref.event_history
FOR VALUES FROM ('2026-01-01') TO ('2027-01-01');
CREATE TABLE IF NOT EXISTS demo_ref.event_history_2027 PARTITION OF demo_ref.event_history
FOR VALUES FROM ('2027-01-01') TO ('2028-01-01');
-- Create future partitions before accepting data outside these ranges.
