# 50–100 million registered users — target architecture (not a benchmark)

Registered accounts ≠ active connections ≠ RPS. Start with measured traffic and SLO. Example: 20% DAU, 30 API calls/DAU/day, 8x peak, 250 measured RPS/pod at 65% capacity.

| Accounts | Daily requests | Average RPS | Peak RPS | Illustrative API pods |
|---:|---:|---:|---:|---:|
| 50M | 300M | 3,472 | 27,778 | 171 |
| 100M | 600M | 6,944 | 55,556 | 342 |

Pods are rounded up and exclude zone failure headroom, workers, gateways, DB and other services. A 250 RPS/pod benchmark is assumed, not measured. Little's law: 55,556 RPS × 0.2 seconds ≈ 11,111 in-flight requests; not the number of logged-in users.

```mermaid
flowchart TB
  U[Users] --> EDGE[DNS CDN WAF]
  EDGE --> GW[Regional gateway and quotas]
  GW --> CELL1[Cell A: stateless API and workers]
  GW --> CELL2[Cell B: stateless API and workers]
  CELL1 --> R1[(Regional cache)]
  CELL2 --> R2[(Regional cache)]
  CELL1 --> P1[(Primary and replicas / shard A)]
  CELL2 --> P2[(Primary and replicas / shard B)]
  P1 --> CDC[CDC / outbox]
  P2 --> CDC
  CDC --> STREAM[Kafka or selected broker]
  STREAM --> BI[(ClickHouse / analytics)]
  STREAM --> SEARCH[Search index]
  CELL1 --> OBS[Telemetry pipeline]
  CELL2 --> OBS
```

## Scaling rules
- Start modular monolith; split independently scaled or isolated bounded contexts based on measured bottlenecks. Do not turn every CRUD into a microservice.
- Edge rate limits, trusted proxy chain, per-tenant quotas, admission control and backpressure; reject overload with retry guidance. Bound every queue and pool. Cache non-sensitive read models with tenant-qualified keys and TTL jitter.
- PostgreSQL: partition large append tables by lifecycle; shard by stable tenant/user ownership only when vertical scaling and replicas no longer suffice. Route reads requiring read-your-write to primary; replica lag is expected. Cross-shard reporting goes to analytics; global uniqueness and cross-shard transactions require explicit designs.
- Pool budget per shard: reserve admin/replication connections; sum all app, worker and maintenance connections across maximum replicas. PgBouncer transaction mode requires compatibility tests for session features. Avoid 342 independent pools of 100 connections.
- Transactional outbox + idempotent consumer; Kafka CDC is for change streams, not mandatory for every command. Retry with bounded exponential backoff and jitter; DLQ and replay audit.
- Separate PII, tenant authorization, encryption, key rotation, data retention, audit and privacy-safe telemetry. Never put production data in labs or AI context.
- Multi-AZ before multi-region; define cell/region failure model, DNS failover and data residency. Active-active writes need explicit ownership/conflict rules. Test point-in-time recovery.
- Use HPA/KEDA based on service demand, queue lag and capacity; protect downstream databases. Canary with SLO gates and rollback. Maintain IaC state security, immutable signed images, least privilege and restore drills.

## Acceptance gates (initial illustrative targets, confirm with business)
Read API p95 <= 200 ms, p99 <= 500 ms; availability 99.9% monthly; error rate < 0.1% under agreed load; zero unauthorized cross-tenant access; zero lost acknowledged business transactions within declared failure model; RPO/RTO agreed per service. 99.9% monthly allows about 43 minutes downtime in 30 days.
Test progressively: baseline -> 1k RPS -> 10k -> 30k -> 60k only in authorized dedicated environments. Collect CPU, GC, pool waits, locks, WAL, replica lag, cache hit, broker lag, saturation and error budget. Include spike, soak, dependency failures, rolling migration, backup restore. Stop if thresholds fail. Publish actual results and cost per 1k requests.
