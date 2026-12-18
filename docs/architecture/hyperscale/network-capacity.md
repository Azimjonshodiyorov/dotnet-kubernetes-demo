# Network and capacity — target design

## Regions and cells
Example only: Region A 10.42.0.0/16, Region B 10.43.0.0/16. Each has 3 failure domains. Public edge subnets host load balancers/NAT only; private app subnets host gateway, frontend, API and worker pools; isolated data subnets host PostgreSQL, broker and cache. Plan separate pod/service CIDRs, IP growth, non-overlap with VPN/on-prem, zone topology and firewall rules. Current Terraform is a small two-AZ example with one NAT gateway, not this target. Per-zone egress and independent failover reduce common failure domains. Use private Kubernetes endpoint, short-lived operator credentials and controlled egress. For on-prem select equivalent routed VLANs, redundant LB and storage; do not blindly reuse AWS CIDRs.

| Source → destination | Allowed traffic (illustrative) |
|---|---|
| Internet → edge | HTTPS TCP 443; HTTP only redirect if necessary |
| Clients → dedicated media edge | WebRTC UDP/TCP/TURN according to configured LiveKit deployment; separate rules and verified port ranges |
| Edge → frontend / API | TLS/re-encrypted HTTP; WebSocket upgrade / SSE; preserve trusted request identity |
| API / workers → PgBouncer → PostgreSQL | TCP 6432 or configured pool port; 5432 private DB; TLS and separate roles |
| API → Redis / RabbitMQ | private TLS endpoints; only intended service identities |
| Workers → object store / ClickHouse / Kafka | scoped TLS; endpoint-specific allowlist |
| Services → IdP / secret store | HTTPS; no public admin or DB access |
| Workloads → telemetry | OTLP 4317/4318 as configured; private scrape targets |
| Operators → cluster | VPN / private endpoint, audited RBAC, no internet-facing admin |

Ports must be derived from selected deployment configs. NetworkPolicy needs a supporting CNI; enforce ingress/egress with explicit DNS, probes, scrape and dependency exceptions. Do not expose Grafana, broker admin or database on public edge.

## Capacity model — not benchmark
100M accounts × 20% DAU × 30 API requests/day = 600M/day; average 6,944 RPS; 8× peak = 55,556 RPS. At hypothetical 250 RPS/pod and 65% utilization: 342 pods total before AZ loss reserve; if three equal zones must survive loss of one, provision at least 513 equivalent pods (171/zone) subject to downstream capacity. One million WebSockets at hypothetical 5,000/node and 65% utilization: 308 nodes before failure reserve; count fanout and message throughput separately. 10k video viewers × 2 Mbps = 20 Gbps edge egress before overhead. AI GPU/token throughput and object storage bandwidth need separate benchmarks. No account count alone proves capacity.

## Evolution
| Stage | Trigger | Change | Gate |
|---|---|---|---|
| Starter | One node meets SLO | Modular monolith, PostgreSQL | Build, restore and authorization tests |
| Enterprise HA | Availability or sustained app saturation | multi-AZ, replicas, PgBouncer, cache, queues | failover, connection budget, load test |
| Split heavy modules | Independent bottleneck/ownership | realtime, media, AI, reporting workers | contracts, replay and independent scale |
| Partition / shard | Measured write/storage bottleneck after tuning | partition lifecycle, stable tenant/user shard key | backfill reconciliation, cross-shard semantics |
| Cells / regions | blast radius, locality, resilience requirements | regional write ownership, routing map, cell-local dependencies | fencing, failover and RPO/RTO test |

Database connection budget: sum per DB/user pool across all PgBouncer instances, workers and maintenance. Do not multiply 342 app pods by default 100 database connections. Set HPA limits according to downstream budgets. RLS tenant scope must be transaction-local and role-restricted. Separate durable state and derived caches. Multi-region active-active writes are not default; ownership and conflict semantics must be explicit.

## Initial proposed release gates
p95 read API ≤200 ms, p99 ≤500 ms, availability 99.9%, errors <0.1% under agreed load; zero unauthorized cross-tenant access. Agree RPO/RTO per service (example target for primary DB: RPO ≤5 min, RTO ≤30 min, not guaranteed). Run synthetic traffic in approved isolated environment: baseline → 1k →10k →30k →60k RPS, then soak, spike, zone loss, backup restore, reconnect storm and failback. Stop on failed gate. Document cost and measured throughput. Current CI failures block production release.
