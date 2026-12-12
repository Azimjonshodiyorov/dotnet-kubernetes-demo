-- Record successful providers separately so retries target failed providers only.
ALTER TABLE notification_outbox
    ADD COLUMN IF NOT EXISTS delivered_providers text[] NOT NULL DEFAULT '{}';
