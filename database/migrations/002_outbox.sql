-- Event DB bilan birga saqlanadi; worker keyin brokerga yetkazadi.
CREATE TABLE IF NOT EXISTS outbox (
 id uuid PRIMARY KEY,
 payload jsonb NOT NULL,
 created_at timestamptz NOT NULL DEFAULT now(),
 sent_at timestamptz,
 attempts integer NOT NULL DEFAULT 0
);
CREATE INDEX IF NOT EXISTS ix_outbox_pending ON outbox(created_at,id) WHERE sent_at IS NULL;
-- Consumer takror yetkazilgan eventni id bo'yicha ajratadi.
CREATE TABLE IF NOT EXISTS processed_events (
 id uuid PRIMARY KEY,
 payload jsonb NOT NULL,
 processed_at timestamptz NOT NULL DEFAULT now()
);
