-- Metadata only: never record access tokens, passwords or request payloads.
CREATE TABLE IF NOT EXISTS request_audit (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    actor text,
    method text NOT NULL,
    route text NOT NULL,
    status_code integer NOT NULL,
    trace_id text NOT NULL,
    occurred_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS ix_request_audit_occurred_at ON request_audit (occurred_at);
-- Idempotency records are scoped to actor + operation + key.
CREATE TABLE IF NOT EXISTS idempotency_requests (
    actor text NOT NULL,
    operation text NOT NULL,
    request_key text NOT NULL,
    request_hash text NOT NULL,
    response_json jsonb,
    status_code integer,
    expires_at timestamptz NOT NULL,
    PRIMARY KEY (actor, operation, request_key)
);
CREATE INDEX IF NOT EXISTS ix_idempotency_expiry ON idempotency_requests (expires_at);
