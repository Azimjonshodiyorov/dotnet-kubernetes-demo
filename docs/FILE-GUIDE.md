# Fayllar bo'yicha qo'llanma

Har bir bo'limning vazifasi, o'zgartiriladigan joyi va tekshiruv usuli.

| Fayl / papka | Nima qiladi | Qachon o'zgartiriladi |
|---|---|---|
| Demo.sln | IDE uchun barcha projectlar | Yangi project qo'shilganda |
| global.json | SDK major va roll-forward | .NET upgrade |
| Directory.Build.props | Target framework, nullable | Umumiy build qoidalari |
| Directory.Packages.props | NuGet versiyalari | Paket upgrade/security |
| .gitignore | Build, secret, state fayllarini gitdan chiqarish | Yangi tool |
| .dockerignore | Build contextni kamaytiradi | Yangi generated folder |
| .env.example | Lokal env contract | Yangi config |
| docker-compose.yml | Lokal tarmoq va service lifecycle | Yangi dependency |
| docker/api.Dockerfile | API build/runtime image | Project nomi yoki SDK |
| docker/worker.Dockerfile | Worker image | Worker nomi yoki SDK |
| docker/frontend.Dockerfile | Angular build va NGINX | UI build output |
| docker/nginx.conf | API proxy va SPA fallback | API service DNS |
| src/Demo.WebAPI/Program.cs | DI, routes, probes, metrics | Yangi adapter/middleware |
| Controllers | HTTP transport | Yangi endpoint |
| Middlewares | Request pipeline | Cross-cutting behavior |
| Filters | MVC action pipeline | MVC-specific validation |
| appsettings*.json | Muhitga mos nonsecret settings | Logging/config |
| Demo.Domain | Business invariant | Yangi business model |
| Demo.Application | Use case / interfaces | Yangi business flow |
| Demo.Persistence | SQL/transaction | Database change |
| Demo.Infrastructure | Redis, S3, Telegram, SMTP va ClickHouse HTTP | Tashqi integratsiya |
| Demo.Shared | Message contracts | Contract version |
| Demo.Worker | Outbox/consumer | Retry/message policy |
| database/migrations | Schema evolution | DB structure change |
| [database/inspect.sql](../database/inspect.sql) | Amaldagi sxema, rollar, ustunlar va cheklovlar | [ERD](database/ARCHITECTURE-UZ.md) bilan solishtirish |
| [scripts/start.ps1](../scripts/start.ps1) | .env yaratish va profil tanlash | Keycloak yoki MinIO ulash |
| database/functions | Reusable SQL | DB calculation |
| database/views | Read models | Reporting |
| database/indexes | Query access paths | EXPLAIN evidence |
| database/seed | Synthetic data | Demo/test data |
| k8s/base/api/deployment.yaml | API pods, resources, probes | Replica/image/resource |
| k8s/base/api/service.yaml | API internal DNS/port | Port contract |
| k8s/base/api/hpa.yaml | Autoscaling reference | Load test target |
| k8s/base/api/pdb.yaml | Voluntary disruption | Availability target |
| k8s/base/frontend | UI pods and service | UI image |
| k8s/base/worker | Background pods | Worker scale |
| k8s/base/config/configmap.yaml | Nonsecret configuration | Env configuration |
| k8s/base/config/external-secret.yaml | Optional external secret | Secret provider |
| k8s/base/networking/ingress.yaml | Routing and TLS example | Domain |
| k8s/base/networking/network-policy.yaml | Optional ingress isolation | Network design |
| k8s/base/networking/certificate.yaml | Optional cert-manager resource | Issuer/DNS |
| k8s/base/kustomization.yaml | Included resources | New resource |
| k8s/overlays/development | Dev composition | Dev overrides |
| k8s/overlays/staging | Staging composition | Staging overrides |
| k8s/overlays/production | HPA/PDB/Ingress composition | Prod requirements |
| helm/demo | Alternative packaging | Parameterized deploy |
| argocd/application.yaml | GitOps source/destination | Repo/cluster |
| terraform/main.tf | VPC/EKS root | Cloud topology |
| terraform/modules | Reusable cloud boundaries | Infrastructure selection |
| terraform/environments | Environment/state guidance | Env isolation |
| observability/prometheus | Scrape configuration | Metrics targets |
| observability/grafana | Datasource provisioning | Dashboards/data sources |
| observability/loki | Log store config | Log retention/shipping |
| observability/tempo | Trace store config | Trace retention |
| observability/opentelemetry | OTLP routing | Telemetry pipeline |
| .github/workflows/ci.yml | Build, test, smoke | Quality gates |
| cd-dev.yml / cd-prod.yml | Manual deploy existing image | Env policy |
| security-scan.yml | Dependency checks | Security policy |
| scripts/build.sh | Build solution/images | Image/project names |
| scripts/deploy.sh | Kustomize render va rollout | Cluster/env, oldindan tayyorlangan Secret |
| scripts/rollback.sh | Undo deployment revision | Recovery |
| scripts/backup.sh | PostgreSQL dump | Backup policy |
| scripts/cleanup.sh | Stop local containers, retain volumes | Local housekeeping |
| scripts/smoke.sh | API smoke test | Endpoint contract |
| tests/ | Unit, integration, architecture | Har feature |
| docs/images | SVG architecture visuals | Topology change |

## Muhim konfiguratsiya tanlovlari
- CPU request scheduler va HPA hisob-kitobida ishlatiladi, limit esa throttlingga sabab bo'lishi mumkin.
- Readiness DBga bog'liq, liveness DBga bog'lanmaydi: DB uzilishida keraksiz restart bo'lmasligi kerak.
- Secretlarni gitga joylamang. Kubernetes Secret base64 bilan kodlanadi, bu encryption emas.
- Development/staging/production uchun alohida cluster yoki namespace va credentials tanlang. Hozirgi overlaylar bir xil demo namespace ishlatadi; bir clusterda yonma-yon ishlatish uchun moslashtiring.
- Docker image tag immutable bo'lishi lozim; latest production uchun yetarli emas.
- PostgreSQL migrationlarni deploydan oldin alohida job bilan boshqaring.
- Terraform state uchun encrypted remote backend va locking tanlang.
- Grafana, Loki va Prometheusni public internetga authsiz chiqarmang.
