# Komponentlar va tekshiruv chegaralari

| Qism | Rejim | Manba va chegara |
|---|---|---|
| .NET 10 API, Angular 21 | Asosiy | [Katalog](../architecture.md), validatsiya, audit, sahifalash, idempotency, API limitlari |
| PostgreSQL 16, pgvector, pg_trgm, PgBouncer | Asosiy | [20 jadval va 7 diagramma](../database/ARCHITECTURE-UZ.md). RLS faqat enterprise sxemasi uchun |
| Redis, RabbitMQ, ClickHouse | Lokal Compose | [Kesh](integration/01-redis.md), outbox, idempotent consumer, xato navbati, hisobot |
| OIDC, JWT, rollar | [Keycloak](backend/10-identity-implementation.md) ixtiyoriy | Serverda autentifikatsiya majburiy. Angular Code + PKCE |
| Hujjat, fayl, tashkilot, kvota, audit va ishlar | [Enterprise](../enterprise/modules.md) | Lokal seed sintetik. Faylning asosiy nusxasi PostgreSQL’da |
| S3 yoki MinIO | [Ixtiyoriy arxiv](integration/07-object-storage.md) | Admin amali. Saqlash muddati va fayl skaneri alohida |
| Telegram va SMTP | [Ixtiyoriy Worker](integration/06-notification-dispatch.md) | Odatiy holatda o‘chiq. Qabul qiluvchi va maxfiy sozlamalar kerak |
| Prometheus, Alertmanager, Grafana, Collector, Loki, Tempo | [Compose](../../observability/README.md) | Metrika, alert, trace va ilova loglari. Tashqi alert manzili berilmagan |
| Kubernetes, Helm, GitHub Actions, Argo CD | [Server namunalari](../deployment.md) | Muhit, registry, TLS, secretlar va klaster talab etiladi |
| Terraform | [AWS](../../terraform/README.md) | VPC/EKS va tanlanadigan ECR/RDS/Redis/IAM. Apply bajarilmagan |
| OpenSearch, KEDA, MetalLB, Kyverno, CDC, HA, k6 | [Laboratoriyalar](../../labs/README.md) va qo‘shimcha manifestlar | Asosiy ilovaga avtomatik ulanmaydi |
| Istio, Cilium, Velero, Longhorn, Hangfire, SignalR | [Qo‘llanma](devops/03-advanced-kubernetes.md) | Loyiha uchun ehtiyoj bo‘lganda tanlanadi |

[Lokal tekshiruv natijalari](operations/05-test-labs.md) · [Barcha mavzular](README.md) · [Serverga tayyorlik mezonlari](../standards/readiness.md)
