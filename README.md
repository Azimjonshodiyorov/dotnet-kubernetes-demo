# .NET Kubernetes Demo


**[Hujjatlar va hisobotlar — rasm, MinIO, Excel, PDF, OCR va lokal imzo](docs/DOCUMENTS-UZ.md)**
**Reusable .NET backend, Angular frontend & cloud-native infrastructure starter template**

.NET 10 · Angular 21 · PostgreSQL 16 + pgvector · PgBouncer · ClickHouse · MCP · Redis · RabbitMQ · Docker · Kubernetes · Helm · Terraform · GitHub Actions · Argo CD · OpenTelemetry

Bu repository yangi loyihalarni boshlash, arxitektura qarorlarini tushunish va DevOps amaliyotini o'rganish uchun yaratilgan. School Catalog faqat almashtiriladigan biznes misolidir.

> **Boshlash uchun** [amaliy qo‘llanma](docs/START-UZ.md) va [texnologiyalar holati](docs/guide/STATUS.md)ni oching. PostgreSQL katalogi umumiy. Tashkilotlar bo‘yicha ajratish `enterprise` sxemasida ishlaydi. Lokal demo, ixtiyoriy integratsiyalar va serverga o‘rnatish alohida sozlanadi.

| Maqsad | Qayerdan boshlash kerak |
|---|---|
| Baza qurilishini ko‘rish | [20 jadval, 7 diagramma, indekslar, triggerlar, RLS va ClickHouse](docs/database/ARCHITECTURE-UZ.md) · [Haqiqiy sxemani tekshirish](database/inspect.sql) |
| Yangi modul yaratish | [Qatlamlar va kod oqimi](docs/architecture.md) · [Yangi loyiha](docs/START-UZ.md) · [Angular](frontend/Demo.Angular/README.md) |
| API va ruxsatlarni tushunish | [OIDC va Keycloak](docs/guide/backend/10-identity-implementation.md) · [Takroriy so‘rov](docs/guide/backend/12-idempotency-lab.md) · [Enterprise](docs/enterprise/modules.md) |
| Ishlayotgan loyihada muammo topish | [Diagnostika jadvali](docs/troubleshooting.md) · [Grafana, Loki, Tempo va alertlar](observability/README.md) · [Tiklash](docs/OPERATIONS-UZ.md) |
| Server tayyorlash | [Kubernetes, Helm va CI/CD](docs/deployment.md) · [AWS modullari](terraform/README.md) · [Tekshirish mezonlari](docs/standards/readiness.md) |

**[Yangi loyiha yaratish va amaliy mashqlar](docs/START-UZ.md)** · [Lokal OpenAPI](http://localhost:8080/openapi/v1.json)

## Hyperscale Architecture Atlas

[Network, app, data, monitoring and recovery diagrams](docs/architecture/hyperscale/README.md) · [Module technology selection](docs/architecture/hyperscale/modules.md) · [Incident and replacement runbook](docs/architecture/hyperscale/operations.md). Target design, not a provisioned or load-tested cluster. For the interactive local atlas open `docs/architecture/hyperscale/atlas.html` in a browser.

## Adaptive Project Builder v2

[Dependency-aware project profiles and generator](platform/README.md#adaptive-project-builder-v2--first-implementation). Existing optional Compose integrations are selected automatically; planned capabilities are explicitly blocked by default. This is not a production deployment generator.

## Enterprise Engineering Platform

[Local control center](platform/README.md) · [Technology catalog](docs/enterprise/technology-adoption.md) · [50–100M target architecture](docs/enterprise/scale-100m.md) · [Independent labs](labs/README.md)

Local portal: run `python -m http.server 8090 --bind 127.0.0.1` in the repository root, then open http://127.0.0.1:8090/platform/. The platform catalogs optional tools and exports a project plan. It does not deploy all technologies or certify production capacity. See each lab's validation status.

[Repository fayllar strukturasi](docs/architecture/repository-layout.md) — feature-based backend placement and stable infrastructure paths.

## Universal Enterprise modules

[Module implementation, setup and boundaries](docs/enterprise/modules.md) · [Repository layout](docs/architecture/repository-layout.md).

## Mundarija

- [Umumiy arxitektura](#1-umumiy-arxitektura)
- [Clean Architecture](#2-clean-architecture)
- [Request lifecycle](#3-request-lifecycle)
- [Outbox va RabbitMQ](#4-outbox-va-rabbitmq)
- [Repository strukturasi](#5-repository-strukturasi)
- [Lokal ishga tushirish](#6-lokal-ishga-tushirish)
- [Kubernetes](#7-kubernetes)
- [CI/CD va GitOps](#8-cicd-va-gitops)
- [Observability](#9-observability)
- [Terraform](#10-terraform)
- [Test va xavfsizlik](#11-test-va-xavfsizlik)
- [Yangi loyihaga moslashtirish](#12-yangi-loyihaga-moslashtirish)
- [Muammolarni aniqlash](#13-muammolarni-aniqlash)

## 1. Umumiy arxitektura

![System architecture](docs/images/system-architecture.svg)

```mermaid
flowchart TB
  U[Browser] --> N[NGINX / Angular]
  N --> A[ASP.NET Core API]
  A --> C[(Redis cache)]
  A --> Bouncer[PgBouncer] --> P[(PostgreSQL + pgvector)]
  A --> CH[(ClickHouse)]
  Analytics[AnalyticsWorker] --> Bouncer
  Analytics --> CH
  MCP[MCP client] --> A
  P --> W[Background Worker]
  W --> R[RabbitMQ]
  R --> Q[Idempotent Consumer]
  Q --> P
  A --> M[Prometheus]
  A --> O[OTel Collector]
  O --> T[Tempo]
  M --> G[Grafana]
  T --> G
```

| Texnologiya | Nima qiladi? | Nega kerak? |
|---|---|---|
| ASP.NET Core | HTTP API, DI, middleware | Backend biznes imkoniyatlarini taqdim etadi |
| Angular | Browser UI | API bilan ishlash |
| PostgreSQL | Durable relational storage | Transaction va data integrity |
| Redis | Tezkor cache | DBga takroriy so'rovlarni kamaytiradi |
| RabbitMQ | Message broker | Asinxron ishlarni ajratish |
| Worker | Outbox publish va consume | HTTP requestdan mustaqil ishlash |
| Docker | Image va container | Bir xil runtime muhiti |
| Kubernetes | Container orchestration | Replica, rollout, self-healing |
| Helm/Kustomize | Manifest boshqaruvi | Muhitlar bo'yicha konfiguratsiya |
| Terraform | Infrastructure as Code | Takrorlanadigan cloud resurslari |
| GitHub Actions | Build/test/deploy automation | Manual xatolarni kamaytiradi |
| Argo CD | GitOps | Git va cluster desired state |
| Prometheus/Grafana | Metrics va dashboard | Yuklama va xatolarni ko'rish |
| OTel/Tempo | Distributed tracing | Request yo'lini kuzatish |
| Loki | Log storage | API va Worker loglarini Collector orqali qidirish |

## 2. Clean Architecture

![Layered architecture](docs/images/clean-architecture.svg)

```mermaid
flowchart LR
  API[WebAPI] --> APP[Application]
  API --> INF[Infrastructure]
  API --> PER[Persistence]
  APP --> DOM[Domain]
  INF --> APP
  PER --> APP
  WORK[Worker] --> SH[Shared]
```

**Dependency rule:** Domain tashqi qatlamlarni bilmaydi. Application biznes use-case va portlarni belgilaydi. Persistence va Infrastructure adapter sifatida portlarni amalga oshiradi. WebAPI composition root bo'lib DI orqali ularni birlashtiradi.

| Qatlam | Fayl misoli | Vazifa |
|---|---|---|
| Domain | School.cs | Entity, invariant va validatsiya |
| Application | Schools.cs | Use-case va repository interface |
| Persistence | PostgresSchools.cs | SQL, Npgsql, transaction |
| Infrastructure | CachedSchools.cs | Redis cache decorator |
| Shared | SchoolCreated.cs | Servislararo contract namunasi |
| WebAPI | Program.cs | DI, health checks, telemetry |
| WebAPI | Controllers/ | HTTP endpoint va status code |
| WebAPI | Middlewares/ | Request ID kabi cross-cutting vazifalar |
| WebAPI | Filters/ | MVC action validatsiyasi |
| Worker | Program.cs | Outbox publisher va consumer |

## 3. Request lifecycle

```mermaid
sequenceDiagram
  participant U as Angular
  participant N as NGINX
  participant A as .NET API
  participant C as Redis
  participant P as PostgreSQL
  U->>N: GET /api/schools
  N->>A: Forward request
  A->>C: Get schools
  alt Cache hit
    C-->>A: Cached JSON
  else Cache miss
    A->>P: SELECT schools
    P-->>A: Rows
    A->>C: SET TTL 30s
  end
  A-->>N: HTTP 200
  N-->>U: JSON
```

Cache-aside model: Redis mavjud bo'lmasa DBga fallback qilinadi. POST muvaffaqiyatli commitdan keyin cache o'chiriladi. Parallel requestlar sabab qisqa muddat eskirgan cache bo'lishi mumkin; bu strong consistency emas.

## 4. Outbox va RabbitMQ

![Outbox flow](docs/images/outbox.svg)

```mermaid
sequenceDiagram
  participant A as API
  participant DB as PostgreSQL
  participant W as Worker
  participant B as RabbitMQ
  A->>DB: BEGIN / INSERT school / INSERT outbox
  A->>DB: COMMIT
  W->>DB: SELECT FOR UPDATE SKIP LOCKED
  W->>B: Publish persistent message
  B-->>W: Publisher confirm
  W->>DB: Mark sent / COMMIT
  W->>B: Consume
  W->>DB: INSERT processed_events ON CONFLICT DO NOTHING
  W->>B: ACK after DB commit
```

Nega outbox? DB yozuvi muvaffaqiyatli bo'lib, broker uzilib qolsa, event keyinroq jo'natilishi uchun DBda saqlanadi. Publisher confirm va DB commit orasida crash bo'lsa duplicate mumkin. Shuning uchun consumer idempotent. Productionda dead-letter, backoff, retry limit, observability va outbox cleanup qo'shilishi zarur.

## 5. Repository strukturasi

```text
dotnet-kubernetes-demo/
├── .github/workflows/        # CI, CD dev/prod, security scan
├── src/
│   ├── Demo.WebAPI/          # HTTP, DI, controller, middleware
│   ├── Demo.Application/     # Use cases, portlar
│   ├── Demo.Domain/          # Entity, biznes qoidalar
│   ├── Demo.Infrastructure/  # Redis va adapterlar
│   ├── Demo.Persistence/     # SQL, Npgsql, transaction
│   ├── Demo.Worker/          # Outbox va consumer
│   └── Demo.Shared/          # Contractlar
├── frontend/Demo.Angular/    # Angular UI
├── tests/                   # Unit, Integration, Architecture
├── docker/                  # API, worker, frontend Dockerfile
├── k8s/base/                # Deployment, Service, config, network
├── k8s/overlays/            # Development, staging, production
├── helm/demo/               # Helm chart
├── argocd/                  # GitOps Application
├── terraform/               # AWS IaC
├── observability/           # Prometheus, Grafana, Loki, Tempo, OTel
├── database/                # Migration, function, view, index, seed
├── scripts/                 # Build, deploy, rollback, backup, cleanup
├── docs/                    # Texnik qo'llanmalar va diagrammalar
├── docker-compose.yml       # Lokal lab
├── Directory.Build.props    # Umumiy MSBuild parametrlar
├── Directory.Packages.props # Markaziy NuGet versiyalari
├── global.json              # .NET SDK tanlash
└── Demo.sln                 # IDE solution
```

Batafsil: [O'zbekcha arxitektura](docs/UZBEK-ARCHITECTURE.md) · [Fayllar katalogi](docs/FILE-GUIDE.md).

## 6. Lokal ishga tushirish

[Eski bazani yangilash, monitoring va PITR](docs/OPERATIONS-UZ.md)

Talablar: Git, Docker Engine/Desktop + Compose v2; kodni IDEda build qilish uchun .NET 10 SDK. Angular alohida build uchun Node.js 22.12+ (22.x).

```bash
git clone https://github.com/Azimjonshodiyorov/dotnet-kubernetes-demo.git
cd dotnet-kubernetes-demo
cp .env.example .env
# .env dagi lokal parollarni o'zgartiring
docker compose config -q
docker compose up --build -d
docker compose ps
bash scripts/smoke.sh
```

PowerShell orqali `./scripts/start.ps1` lokal parollarni yaratadi va Compose’ni ishga tushiradi. Keycloak va MinIO uchun `./scripts/start.ps1 -Identity -Storage`. Mavjud `.env` saqlanadi. Eski faylni [.env.example](.env.example) bilan solishtiring.

| Manzil | Vazifasi |
|---|---|
| http://localhost:4200 | Angular UI |
| http://localhost:8080/api/schools | API |
| http://localhost:8080/health/live | Process health |
| http://localhost:8080/health/ready | DB readiness |
| http://localhost:8080/metrics | Prometheus metrics |
| http://localhost:9090 | Prometheus |
| http://localhost:3000 | Grafana |
| http://localhost:9093 | Alertmanager |

```bash
curl -X POST http://localhost:8080/api/schools \
  -H 'Content-Type: application/json' \
  -d '{"name":"Demo school","region":"Tashkent"}'
curl http://localhost:8080/api/schools
docker compose exec postgres psql -U demo -d demo -c "SELECT * FROM outbox;"
docker compose exec postgres psql -U demo -d demo -c "SELECT * FROM processed_events;"
```

Yangi volume barcha migratsiyalarni oladi. Mavjud baza uchun [migratsiya ketma-ketligi](docs/database/ARCHITECTURE-UZ.md) bo‘yicha yetishmayotgan fayllarni qo‘llang.

## 7. Kubernetes

[25 ta Kubernetes mavzusi — maqolalar va amaliy mashqlar](docs/guide/devops/05-kubernetes-25.md)

![Kubernetes topology](docs/images/kubernetes.svg)

```mermaid
flowchart TB
  U[Client] --> I[Ingress Controller / TLS]
  subgraph K[Kubernetes namespace demo]
    I --> F[Frontend Service]
    F --> FP[Angular Pods]
    FP --> S[API Service]
    S --> A1[API Pod 1]
    S --> A2[API Pod 2]
    H[HPA] -. scales .-> A1
    H -. scales .-> A2
    C[ConfigMap / Secret] -. config .-> A1
    C -. config .-> A2
    C -. config .-> W[Worker Deployment]
  end
  A1 --> P[(External PostgreSQL / Redis)]
  A2 --> P
  W --> P
  W --> R[RabbitMQ]
```

| Manifest | Vazifasi |
|---|---|
| Deployment | Replica va rolling update |
| Service | Stable DNS va load distribution |
| HPA | CPU targetga qarab scaling |
| PDB | Voluntary disruptionni cheklash |
| ConfigMap | Maxfiy bo'lmagan config |
| Secret/ExternalSecret | Credential injection, secret store |
| Ingress | Domain routing va TLS |
| Certificate | cert-manager orqali sertifikat |
| NetworkPolicy | Pod trafik chegaralari |
| Kustomization | Base + overlay kompozitsiyasi |

```bash
bash scripts/build.sh
kind load docker-image demo-api:local demo-frontend:local demo-worker:local
# PostgreSQL, Redis, RabbitMQ cluster ichidan reachable bo'lishi kerak.
# DBga barcha migrations SQL fayllarini qo'llang.
# docs/deployment.md bo‘yicha ikkala Secret va KUBE_CONTEXT ni tayyorlang.
bash scripts/deploy.sh development --render
bash scripts/deploy.sh development
kubectl -n demo get pods,svc
kubectl -n demo port-forward svc/frontend 4200:80
```

Production uchun registry, DNS, TLS, metrics-server va ingress controller kerak. Helm va Kustomize API, frontend hamda Worker’ni qamraydi. Bitta muhit uchun bitta boshqaruv usulini tanlang.

## 8. CI/CD va GitOps

![Delivery pipeline](docs/images/cicd.svg)

```mermaid
flowchart LR
  DEV[Developer] --> PUSH[Git push / PR]
  PUSH --> CI[CI build + tests]
  CI --> SMOKE[Compose smoke]
  SMOKE --> REVIEW[Review]
  REVIEW --> REG[Registry image]
  REG --> CD[Manual CD workflow]
  CD --> STAGE[Target cluster]
  GIT[Git desired state] --> ARGO[Argo CD manual sync]
  ARGO --> STAGE
```

CI build va test qiladi. CD mavjud registry image tagini deploy qiladi. Registryga image push hozir alohida amal. KUBE_CONFIG va REGISTRY_PREFIX har GitHub Environment bo'yicha sozlanadi. Production approval va restricted credentials tavsiya etiladi. Argo CD manual sync misoli CDga alternativ.

## 9. Observability

```mermaid
flowchart LR
  API[API] -->|metrics endpoint| PROM[Prometheus]
  API -->|OTLP traces| COL[OTel Collector]
  COL --> TEM[Tempo]
  LOG[API va Worker loglari] --> COL --> LOKI[Loki]
  PROM --> G[Grafana]
  TEM --> G
  LOKI --> G
```

Prometheus API, Collector, PostgreSQL, Redis va RabbitMQ ko‘rsatkichlarini yig‘adi. API va Worker OTLP orqali loglarni Loki’ga, trace’larni Tempo’ga yuboradi. [Diagnostika misollari](observability/README.md).

PromQL misollari (metric mavjudligini Prometheus UI orqali tekshiring):
```promql
sum(rate(http_requests_received_total[5m]))
histogram_quantile(0.95, sum by (le) (rate(http_request_duration_seconds_bucket[5m])))
```

## 10. Terraform

```mermaid
flowchart TB
  TF[Terraform] --> V[VPC]
  V --> E[EKS private subnets]
  V -. optional .-> DB[RDS PostgreSQL]
  V -. optional .-> R[ElastiCache]
  TF -. optional .-> CR[ECR]
  TF -. optional .-> IAM[IAM]
```

Root VPC/EKS namunasidir. RDS, Redis, ECR, IAM alohida modullar sifatida moslashtiriladi. Terraform state maxfiy bo'lishi mumkin; remote encrypted backend va locking ishlating. Hozir AWS resurslari yaratilmagan.

```bash
cd terraform
terraform init
terraform validate
terraform plan
# Apply faqat narx va security reviewdan so'ng.
```

## 11. Test va xavfsizlik

```bash
dotnet restore Demo.sln
dotnet build Demo.sln -c Release
dotnet test tests/Demo.UnitTests
dotnet test tests/Demo.ArchitectureTests
# Testcontainers uchun Docker kerak
dotnet test tests/Demo.IntegrationTests
```

- Unit test: Domain qoidalarini DBsiz tekshiradi.
- Integration test: haqiqiy PostgreSQL bilan connection tekshiradi.
- Architecture test: Domain tashqi qatlamlarga bog'lanmasligini tekshiradi.
- Smoke test: API health, POST, GET, metrics; CI consumer natijasini ham tekshiradi.
- Secrets: .env commit qilinmaydi, productionda secret store ishlating.
- Auth/RBAC, rate limit, threat model, TLS, backup restore, vulnerability remediation — production oldidan majburiy review.
- Standart lokal rejim anonim. Serverda `Identity__Authority` va `Identity__Audience` ni sozlang.

## 12. Yangi loyihaga moslashtirish

1. GitHub repository Settings → General → Template repository ni belgilang (agar ruxsat mavjud bo'lsa).
2. Use this template yoki clone/fork orqali yangi repo yarating.
3. Demo.sln va Demo.* project/namespace nomlarini IDE refactor yordamida almashtiring.
4. Docker entrypoint, CI path, registry image, Kubernetes resource nomlari va cache keylarni moslang.
5. School entity o'rniga biznes entitylar, use-case, SQL migration va UI yozing.
6. Config va secrets contractini tekshiring.
7. Build/test → Compose → staging → production review.

## 13. Muammolarni aniqlash

```bash
docker compose logs -f api worker postgres
kubectl -n demo get pods
kubectl -n demo describe pod POD_NAME
kubectl -n demo logs deployment/api
kubectl -n demo rollout status deployment/api
bash scripts/rollback.sh api
bash scripts/backup.sh
```

| Muammo | Tekshirish |
|---|---|
| API 500 | API log, SQL schema, connection string |
| Readiness fail | PostgreSQL reachability va migrations |
| ImagePullBackOff | Registry credential, tag, kind image load |
| CrashLoopBackOff | Container log, config, resource limit |
| Outbox yuborilmayapti | Worker log, RabbitMQ URI, pending rows |
| Cache eskirgan | Redis TTL va invalidation |
| TLS xatolik | DNS, Ingress, certificate, secret |

## Qo'shimcha dokumentatsiya

- [Arxitektura va patternlar (UZ)](docs/UZBEK-ARCHITECTURE.md)
- [Fayllar va konfiguratsiyalar (UZ)](docs/FILE-GUIDE.md)
- [Deployment](docs/deployment.md)
- [Troubleshooting](docs/troubleshooting.md)
- [Terraform](terraform/README.md)
- [GitHub Actions](https://github.com/Azimjonshodiyorov/dotnet-kubernetes-demo/actions)

## Enterprise qo'llanmalar

- [Backend: Result, FluentValidation, middleware, rate limit, Telegram va resilience](docs/enterprise/backend.md)
- [PostgreSQL architecture va ERD](docs/enterprise/database.md)
- [Advanced Kubernetes va optional infrastructure](docs/enterprise/infrastructure.md)
- [Senior Developer handbook](docs/enterprise/handbook.md)

## Enterprise Engineering — alohida mavzular

[To'liq o'zbekcha qo'llanmalar katalogi](docs/guide/README.md) · [Implementatsiya holati](docs/guide/STATUS.md)

- [System design va loyiha chegaralari](docs/guide/architecture/01-system-design.md)
- [Clean Architecture va dependency inversion](docs/guide/architecture/02-clean-architecture.md)
- [API response, HTTP status va pagination](docs/guide/backend/01-api-contract.md)
- [FluentValidation va Result Pattern](docs/guide/backend/02-validation-result.md)
- [Middleware, filter va exception handling](docs/guide/backend/03-middleware.md)
- [Authentication, Authorization, RBAC va ABAC](docs/guide/backend/04-security.md)
- [Rate limiting, quota va concurrency](docs/guide/backend/05-rate-limiting.md)
- [ERD, normalization va schema design](docs/guide/data/01-modeling.md)
- [Transaction, MVCC va locking](docs/guide/data/02-transactions-locks.md)
- [Index, EXPLAIN va query optimization](docs/guide/data/03-indexing.md)
- [Migration, partitioning va reporting](docs/guide/data/04-migrations-partitions.md)
- [PgBouncer, replication, Patroni va backup](docs/guide/data/05-ha-backup.md)
- [Redis cache va consistency](docs/guide/integration/01-redis.md)
- [RabbitMQ, Outbox, Inbox va DLQ](docs/guide/integration/02-rabbitmq.md)
- [Telegram notification va alert routing](docs/guide/integration/03-telegram.md)
- [Timeout, retry, circuit breaker va bulkhead](docs/guide/integration/04-resilience.md)
- [MinIO, OpenSearch, Hangfire va SignalR](docs/guide/integration/05-storage-search-jobs.md)
- [Docker va Compose](docs/guide/devops/01-docker.md)
- [Kubernetes core: deployment, service, probes, network](docs/guide/devops/02-kubernetes.md)
- [KEDA, Cilium, Istio, MetalLB, Velero va policies](docs/guide/devops/03-advanced-kubernetes.md)
- [CI/CD, Helm, Argo CD va Terraform](docs/guide/devops/04-delivery.md)
- [Logs, metrics, traces va alerting](docs/guide/operations/01-observability.md)
- [Testing pyramid va performance](docs/guide/operations/02-testing.md)
- [Runbook, incident, SLO va disaster recovery](docs/guide/operations/03-incident.md)

## Engineering readiness

See [acceptance gates](docs/standards/readiness.md) before using this starter for production. Identity settings use `Identity__Enabled`, `Identity__Authority` and `Identity__Audience`; legacy `Auth__Authority`, `Auth__Audience` and Development-only `Auth__LocalDemo` remain supported when canonical settings are absent.

## Enterprise engineering standards (2026)

[Priority matrix and international references](docs/standards/README.md). The project targets .NET 10 LTS; [migration and validation gate](docs/standards/dotnet-upgrade.md). Build and runtime verification are still required.
