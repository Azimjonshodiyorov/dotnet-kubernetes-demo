# Universal Application Platform — Hyperscale Blueprint

**Target architecture, not a deployed cluster.** Inspected main at `833da4e8e46d4e42007321c9737bb31783733625`. Existing code/config is not proof of runtime success. The demo contains .NET 10, Angular, PostgreSQL/pgvector, PgBouncer, Redis, RabbitMQ, ClickHouse, optional Keycloak and S3/MinIO archive, OTel/Prometheus/Grafana/Loki/Tempo; 91 technology catalog entries include planned/lab items. CI was failing at inspection. Do not launch production on this evidence.

## System topology

[Detailed network connections, multi-region cells and incident decision flow (editable Mermaid)](topology.md).

## Architecture atlas

### 01 · Network / edge / 3-zone cell

![01 · Network / edge / 3-zone cell](diagrams/01-network.svg)

Target; AWS terminology is illustrative, on-premises equivalents are possible. Private data plane; public media only through dedicated ingress.

### 02 · Application / module boundaries

![02 · Application / module boundaries](diagrams/02-app-modules.svg)

Start modular monolith; extract by measured load, ownership and fault isolation. Each service owns its data and contracts.

### 03 · Data ownership / replication / CDC

![03 · Data ownership / replication / CDC](diagrams/03-data.svg)

Target regional cell. PostgreSQL owns writes, replicas serve eligible reads; analytics and search are derived, never write authorities.

### 04 · Observability / incident loop

![04 · Observability / incident loop](diagrams/04-observability.svg)

Metrics and traces are sampled or bounded; never log credentials, raw tokens, or sensitive chat content.

### 05 · Chat / files / audio-video / AI

![05 · Chat / files / audio-video / AI](diagrams/05-realtime-media.svg)

Four separate traffic paths. Large bytes and media do not transit ordinary CRUD API. Durable messages survive disconnected clients.

### 06 · Delivery / change / recovery

![06 · Delivery / change / recovery](diagrams/06-delivery-recovery.svg)

Change one workload at a time. Data migrations are forward-compatible; rollback does not automatically reverse a schema.

[Module technology selection](modules.md) · [Network and capacity](network-capacity.md) · [Incident and replacement runbook](operations.md) · [Interactive architecture atlas](atlas.html)

## Decision
One modular platform; optional profiles. Starter: one .NET application + PostgreSQL, Angular/Nginx, local Docker. Enterprise: HA, restricted runtime roles, optional identity/cache/broker/object storage, metrics and backups. Hyperscale: independently scaled cells, regional ownership, isolated realtime/media/AI, data pipelines and tested failover. Do not deploy redundant alternatives together by default. Keep existing directory layout and API contracts; extract services only with measured evidence. Existing school catalog is shared, not tenant-isolated.
