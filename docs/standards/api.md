# API contract standard
Use OpenAPI as machine-readable HTTP contract; distinguish contract version from deployment version.
Success envelope is a project convention; errors use RFC 9457 ProblemDetails.
- 200 read, 201 create with Location when resource route exists, 204 delete, 400 validation, 401 unauthenticated, 403 unauthorized, 404 absent, 409 conflict, 429 quota, 500 unexpected failure.
- Pagination: bounded limit, stable ordering and opaque cursor for large changing datasets.
- Idempotency-Key for retried create/payment-like operations: scope to actor and operation; store request fingerprint and response atomically; reject different payload reuse.
- Correlation: trace ID in response and logs; no stack traces or secret values.
- Verify via schema/contract tests and backwards compatibility checks.
Current demo has response and ProblemDetails examples; pagination, idempotency key and OpenAPI publication still need implementation.
Sources: https://spec.openapis.org/oas/latest.html and https://www.rfc-editor.org/rfc/rfc9457