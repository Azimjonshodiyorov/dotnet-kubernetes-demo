# System topology — target

The graph shows logical connectivity, not one linear request through every component. Solid links are data/control flows; dotted links are operational/telemetry relationships. Optional workloads are enabled only by project profile. AWS VPC/EKS is one example, not a requirement.

```mermaid
flowchart TB
  U[Web / mobile / external API] --> E[DNS / CDN / WAF]
  U <-->|OIDC login| IDP[Keycloak HA]
  E --> LB[Regional HTTPS LB]
  U <-->|WebRTC media| MLB[Dedicated media LB / TURN]
  subgraph CELL["Regional cell · three availability zones"]
    direction TB
    LB --> G[Gateway API / Envoy or YARP]
    G --> UI[Angular / Nginx]
    G --> API[Stateless ASP.NET Core APIs]
    G --> RT[SignalR gateway]
    API --> AUTH[RBAC / OpenFGA]
    API --> CACHE[(Redis / Valkey)]
    RT <--> CACHE
    RT --> CHAT[Chat application]
    API --> POOL[PgBouncer]
    CHAT --> POOL
    POOL --> PG[(PostgreSQL primary)]
    PG -->|WAL replication| REP[(Standbys AZ B / C)]
    POOL -->|eligible reads| REP
    PG -->|outbox| PUB[Outbox publisher]
    PUB --> MQ[RabbitMQ]
    MQ --> W[Notification / media / import workers]
    W --> POOL
    PG -->|logical CDC| CDC[Debezium]
    CDC --> K[Kafka]
    K --> BI[(ClickHouse)]
    K --> SEARCH[(OpenSearch)]
    API -->|query| BI
    API -->|query| SEARCH
    API -->|issue scoped URL| U
    U -->|signed multipart via storage endpoint| S3[(Private objects / S3)]
    W --> S3
    MLB --> SFU[LiveKit SFU]
    SFU -->|recording jobs| W
    API --> AI[AI gateway / model workers]
    AI --> V[(pgvector / Qdrant)]
    AI -->|stream via SSE / WS| G
    PG -->|base backup + WAL archive| BACKUP[(Isolated backup storage)]
  end
  IDP --> IDB[(Identity database HA)]
  SEC[OpenBao / secret store] -.-> API
  SEC -.-> W
  API -.-> OT[OTel / Prometheus]
  RT -.-> OT
  PG -.-> OT
  MQ -.-> OT
  SFU -.-> OT
  AI -.-> OT
  OT --> OBS[Grafana / Loki / Tempo / Pyroscope]
  OT --> ALERT[Alertmanager / SLO]
  GIT[GitHub CI / signed images / Argo CD] -.-> G
  GIT -.-> API
  GIT -.-> W
  ALERT --> OPS[On-call / runbooks]
  OPS -.-> GIT
```

## Fault isolation by cell

```mermaid
flowchart TB
 U[Users] --> EDGE[Global routing / CDN / WAF]
 EDGE --> RA[Region A]
 EDGE --> RB[Region B]
 RA --> A1[Cell A1: app / realtime / workers]
 RA --> A2[Cell A2: app / realtime / workers]
 RB --> B1[Cell B1: app / realtime / workers]
 A1 --> D1[(Owned PostgreSQL shard + local dependencies)]
 A2 --> D2[(Owned PostgreSQL shard + local dependencies)]
 B1 --> D3[(Owned PostgreSQL shard + local dependencies)]
 D1 -.-> BK[Encrypted offsite backups / DR replicas]
 D2 -.-> BK
 D3 -.-> BK
 ROUTE[Tenant to cell directory] -.-> EDGE
```

A cell owns writes for an assigned tenant/user range. Traffic is not automatically sent to an arbitrary other cell on failure: failover requires verified data availability, fencing, capacity and routing ownership. Region and cell counts follow measured demand and data residency. Identity availability is separately budgeted.

## Incident decision flow

```mermaid
flowchart TD
 A[Alert or customer report] --> B[Confirm scope and SLO impact]
 B --> C[Compare deploy time and traces]
 C --> D{Recent compatible release caused error?}
 D -->|Yes| E[Stop rollout / route back to stable]
 D -->|No| F{Dependency saturated or unavailable?}
 F -->|Yes| G[Apply domain runbook / bounded load]
 F -->|No| H[Investigate code / query / network]
 E --> I[Verify SLO and data integrity]
 G --> I
 H --> I
 I --> J{Recovery confirmed?}
 J -->|No| B
 J -->|Yes| K[Postmortem / regression test / ADR]
```

[Operations and replacement protocol](operations.md) · [Module selection](modules.md) · [Capacity](network-capacity.md)
