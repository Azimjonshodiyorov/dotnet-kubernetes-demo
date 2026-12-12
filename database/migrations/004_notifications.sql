CREATE TABLE IF NOT EXISTS notification_outbox (
    id uuid PRIMARY KEY,
    attempts integer NOT NULL DEFAULT 0,
    next_attempt_at timestamptz NOT NULL DEFAULT now(),
    sent_at timestamptz
);
CREATE INDEX IF NOT EXISTS ix_notification_pending
    ON notification_outbox(next_attempt_at, id)
    WHERE sent_at IS NULL AND attempts < 5;
