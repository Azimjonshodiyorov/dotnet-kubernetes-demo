# Incident and component replacement

## Incident flow
Detect → scope blast radius → identify last change → correlate metrics/logs/traces → mitigate with bounded action → verify SLO and business integrity → document root cause and preventive test.

| Failure domain | Signal | Safe mitigation / fix | Validation |
|---|---|---|---|
| DNS / edge | DNS resolution, TLS errors, 4xx/5xx by edge | Check DNS change, cert expiry, origin health; revert config or route to healthy cell | Restore synthetic checks from multiple locations; preserve TTL and cert validity |
| Gateway / proxy | p95, 502/504, active sockets, upstream resets | Compare trace to upstream; isolate bad routes, drain unhealthy instance; trust only known proxy headers | Canary config and verify auth / WS reconnect |
| API | RED metrics, GC, thread pool, CPU, readiness | Compare deploy and dependency spans; rollback compatible image, bound concurrency; scale only if downstream has capacity | Error budget recovery, representative read/write checks |
| Keycloak | Login p95, refresh failures, signing key fetch, DB waits | Keep valid cached keys for allowed JWT lifetime; restore IdP/DB; never bypass auth | New login, refresh, logout, issuer/audience and tenant isolation |
| Authorization / RLS | Unexpected denies or any cross-tenant access | Fail closed; isolate affected endpoints, revoke access, audit; compare policy version | Negative tenant tests and reviewed data exposure investigation |
| PgBouncer | cl_waiting, maxwait, server pool saturation | Inspect pg_stat_activity, locks and transactions; cap app concurrency; adjust per-role budget after load test | Wait and timeout return to target; preserve admin headroom |
| PostgreSQL primary | Write errors, replication lag, WAL / disk | Fence old primary; promote eligible replica using operator; route writes only after leader verified | Reconcile acknowledged writes against RPO, read-after-write; rejoin old node as standby |
| PostgreSQL slow | EXPLAIN, lock waits, rows vs estimates, I/O | Use read-only stats first; tune query/index, batch; cancel reviewed blockers; avoid blanket kill | Compare query p95, write amplification and plan stability |
| Redis | Hit ratio, evictions, latency, memory | Use bounded DB fallback, jitter, single-flight; restore cluster; cache is not source of truth | Rebuild cache gradually, tenant-key tests |
| RabbitMQ | Queue age, ready/unacked, redelivery | Pause producers if needed; inspect failing consumer, retry budget and DLQ; scale within DB budget | Replay by event ID, verify no duplicate business side effects |
| Kafka / CDC | Consumer lag, slot retained WAL, broker ISR | Recover consumers/connectors, cap source WAL risk; snapshot/rebuild under approved plan | Offset and count reconciliation; no silent event loss |
| Files / storage | 5xx, capacity, checksum mismatch, scan queue | Stop publishing unscanned files; retry multipart; abort abandoned uploads; restore from verified object backup | Checksum/object metadata match; authorization and retention tests |
| Chat / realtime | Connection churn, send lag, reconnect rate | Drain failing node; reconnect jitter and cursor catchup; preserve durable messages | Ordering, membership, offline replay and dedupe |
| Media / AI | Packet loss, RTT, GPU queue, token latency | Admission control; lower bitrate, route new rooms/jobs to healthy nodes; fallback provider by policy | Quality checks, no cross-tenant recording/data leak, cost within budget |
| Monitoring | Missing scrapes, exporter queue, dropped spans | Check collector/target independently; cap cardinality and sampling; restore alerting | End-to-end test alert and independent synthetic probes |
| Region / AZ | Multiple health signals, replication lag, failover error | Follow declared RPO/RTO; fence write ownership, route eligible traffic, protect surviving capacity | Verify integrity, dependencies, SLO and controlled failback |

## Replacement protocol
1. Create ADR with measured bottleneck, expected benefit, alternatives and rollback owner. Inventory data, traffic, schemas, clients, permissions and cost.
2. Add new adapter behind stable interface/contract. Version configuration, set timeout and circuit breaker; no hidden fallback for authorization.
3. Test in isolated environment with synthetic data. Backfill from authoritative store and replay CDC/outbox from recorded checkpoint. Reconcile counts, checksums and domain invariants.
4. Shadow non-side-effecting reads and compare; canary a small eligible tenant/cell. For writes keep single authoritative owner, fence before switch; use idempotency and reconciliation. Do not blindly mirror side effects.
5. Monitor p95/p99, error rate, saturation, lag, correctness and SLO burn. Stop/revert traffic on threshold breach; ensure old version can read current schema. Never automatically reverse destructive migrations.
6. Drain old workloads, retain verified backups and rollback window; delete old storage only with approved retention and restore evidence.

Examples: Redis → Valkey (compatibility, warm cache); RabbitMQ → Kafka only if replay/stream needs justify semantic redesign; PostgreSQL → sharded PostgreSQL only with stable routing and tested ownership; SQL FTS → OpenSearch via rebuild/alias; local file DB → S3 via checksummed copy and reference cutover; Keycloak → other IdP via explicit subject mapping and issuer transition. Do not use a broker or cache as substitute for durable data.

## Read-only triage commands (approved context)
```bash
kubectl config current-context
kubectl -n demo get pods,svc,deploy,hpa
kubectl -n demo get events --sort-by=.lastTimestamp
kubectl -n demo rollout status deployment/api --timeout=30s
kubectl -n demo logs deployment/api --since=15m
```
Check context before commands; logs may contain sensitive data, redact before sharing. Use monitoring SQL roles and existing postgres runbook. Failover, restore, rollback and production mutations require incident owner authorization. Verify restored data in isolation first.

[Existing API runbook](../../runbooks/api-errors.md) · [PostgreSQL runbook](../../runbooks/postgres.md) · [Readiness](../../standards/readiness.md)
