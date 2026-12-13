# Modul uchun texnologiya tanlovi

Default recommendations for this .NET/PostgreSQL stack, not universal rankings. Code/config status is based on repository inspection, not executed tests. Target modules must be implemented and validated independently. In production choose one primary implementation per capability.

| Module | Recommended stack | Repository status | Alternative | Change trigger / migration |
|---|---|---|---|---|
| Identity / SSO | Keycloak + OIDC PKCE | Mavjud kod / optional | Managed IdP / Entra ID | Login latency, session DB saturation; issuer migration and account mapping |
| Users / Organizations | ASP.NET Core + PostgreSQL | Mavjud kod | Directory service + SCIM | Lifecycle across systems; separate directory ownership |
| Permissions / Tenant | PostgreSQL RLS + RBAC; OpenFGA for ReBAC | RLS kod, OpenFGA lab | SpiceDB or OPA for policy | Complex resource relationships; shadow compare denies before cutover |
| Chat | SignalR + PostgreSQL message/outbox + Redis backplane | Target | Managed SignalR; dedicated conversation shards | Connections, fanout, message lag; cursor replay |
| Realtime / Presence | SignalR / WebSocket; SSE for one-way | Target | Managed realtime gateway | Socket memory, reconnect storm; drain connections and resume |
| Files | S3 API / MinIO + signed multipart + PostgreSQL metadata | Archive adapter exists; direct upload target | Managed S3 / Ceph RGW; tus for resumable HTTP | Storage throughput, scan backlog; copy objects, checksum, switch resolver |
| Voice / Video | LiveKit SFU + TURN / WebRTC | Target | Managed LiveKit / other SFU | Room bandwidth, packet loss; one self-hosted room fits one node |
| Broadcast / Media | FFmpeg workers + HLS / DASH + CDN | Target | Managed transcoder / media CDN | Transcode backlog, origin egress; dual outputs then switch manifests |
| Notifications | RabbitMQ + worker + Telegram/SMTP; FCM/Web Push | School event adapters exist; per-user routing target | Novu / managed provider | Provider failures; bounded retries and per-recipient dedupe |
| Workflow | SQL state machine + history | Mavjud kod | Temporal for durable code; Elsa for visual workflows | Long-running steps / timers; version workflows, drain old executions |
| Background Jobs | Worker + RabbitMQ; SQL queue for simple reports | Mavjud kod | Hangfire / Quartz / Temporal as selected | Queue age and saturation; bounded concurrency, idempotent jobs |
| Integration | HttpClient resilience + OpenAPI + outbox/inbox | Mavjud kod, partial | gRPC/AsyncAPI; Kafka for replay | Contract breakage, retries; compatible versions and contract tests |
| Search | PostgreSQL FTS / pgvector | SQL code | OpenSearch; Qdrant for vector specialization | Search p95, recall and DB load; CDC backfill then alias switch |
| Reporting / BI | ClickHouse + batch worker | Mavjud kod | Debezium/Kafka + ClickHouse + Superset | OLTP impact, freshness; reconcile counts before routing reads |
| Audit | PostgreSQL append-only history + restricted role | Mavjud kod, partial | Immutable object archive / SIEM | Retention and audit volume; checksummed export and replay |
| Config / Secrets | Typed .NET config + OpenBao / External Secrets | Config code; secret manager target | Cloud secret manager; OpenFeature/Unleash | Rotation and feature rollout; dual credentials with expiry |
| Localization | ASP.NET Core localization + Angular i18n | Partial | Translation management service | More locales and release cadence; fallback and missing-key checks |
| Import / Export | CsvHelper / ClosedXML + staging + worker | JSON baseline; CSV/XLSX target | Streaming CSV, Parquet / DuckDB | RAM and import duration; bounded batches, idempotency |
| Billing / Quota | PostgreSQL atomic quotas + immutable usage ledger | Quota code; ledger target | OpenMeter / Lago | Hot quota rows, billing reconciliation; provider webhooks and dedupe |
| AI / RAG | Microsoft.Extensions.AI or Semantic Kernel + pgvector + SSE | MCP and pgvector samples; AI target | vLLM / managed model APIs; Qdrant | GPU saturation, token cost, eval; canary and model routing |
| Voice AI | WebRTC + STT + LLM + TTS | Target | Managed speech / local Whisper and TTS | End-to-end latency and language quality; consent, fallback |
| Admin | Angular + typed API + Grafana for operations | Console code | Dedicated admin shell / Backstage for engineers | UI complexity; split feature routes, preserve role checks |

## Required module contract
- Versioned domain API and data ownership, no direct writes into another service's database; modular monolith may share a physical database with separate schema ownership.
- Tenant scoped authentication and authorization, idempotent commands, bounded queries, timeouts, backpressure, privacy-aware logs, audit and health.
- Each optional profile declares dependencies, version compatibility, secrets, migrations, smoke/integration/negative tests and rollback plan. Generator must refuse incompatible options.
- Module extraction uses outbox/CDC, backfill and reconciliation; avoid non-atomic dual writes. Remove old path only after shadow comparisons and rollback window.
- SignalR Redis scale-out needs affinity except documented exceptions; persist chat and replay missed messages. LiveKit self-hosted room fits one node. S3 presigned URLs are scoped and short-lived, upload completion verifies checksum/size and scanning; do not expose quarantine. Temporal activities with side effects still need idempotency. OpenFGA complements Keycloak, not replacement for authentication or tenant isolation.

## Upstream reading
- https://learn.microsoft.com/en-us/aspnet/core/signalr/scale
- https://docs.livekit.io/transport/self-hosting/distributed/
- https://docs.aws.amazon.com/AmazonS3/latest/userguide/mpuoverview.html
- https://docs.aws.amazon.com/AmazonS3/latest/userguide/using-presigned-url.html
- https://docs.temporal.io/durable-execution
- https://openfga.dev/docs
