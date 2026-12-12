-- Schedule only after defining the retention contract with clients.
-- Expired keys become reusable after deletion; retries after retention can create new records.
DELETE FROM idempotency_requests
WHERE expires_at < now();
