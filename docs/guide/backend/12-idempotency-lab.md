# Idempotency-Key lab
```mermaid
sequenceDiagram
 Client->>API: POST + Idempotency-Key
 API->>DB: Claim unique actor/operation/key
 API->>DB: Insert school + outbox + response
 DB-->>API: Commit
 Client->>API: Retry same key + payload
 API->>DB: Read committed response
 API-->>Client: Same school ID
```
POST /api/v1/schools requires Idempotency-Key. Same actor/key/payload returns stored entity; different payload returns 409. Response traceId is per request. Legacy POST remains non-idempotent. V1 write bypasses Redis decorator; existing legacy list cache can remain stale until 30-second TTL. The retention cleanup SQL is manual; do not run until clients agree on retry window. For multi-issuer identity scope actor by issuer and subject, and add tenant policy. Test concurrent same key, different hash, rollback, and expiry.
