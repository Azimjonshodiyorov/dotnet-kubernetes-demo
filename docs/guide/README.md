# O‘zbekcha qo‘llanmalar

[Asosiy sahifa](../../README.md) · [Komponentlar holati](STATUS.md) · [Fayllar xaritasi](../FILE-GUIDE.md)

## Loyiha va arxitektura

- [Baza arxitekturasi va amaldagi jadvallar](../database/ARCHITECTURE-UZ.md)
- [Yangi loyiha va modul yaratish](../START-UZ.md)
- [Angular, OIDC va brauzer sessiyasi](../../frontend/Demo.Angular/README.md)
- [System design va loyiha chegaralari](architecture/01-system-design.md)
- [Clean Architecture va dependency inversion](architecture/02-clean-architecture.md)
- [Arxitektura va amaliy misollar](../UZBEK-ARCHITECTURE.md)

## API va xavfsizlik

- [API response, HTTP status va pagination](backend/01-api-contract.md)
- [FluentValidation va Result Pattern](backend/02-validation-result.md)
- [Middleware, filter va exception handling](backend/03-middleware.md)
- [Authentication, Authorization, RBAC va ABAC](backend/04-security.md)
- [Rate limiting, quota va concurrency](backend/05-rate-limiting.md)
- [C# uslubi](backend/09-code-style.md)
- [Keycloak va JWT](backend/10-identity-implementation.md)
- [Audit va takroriy yozuvlar](backend/11-audit-idempotency.md)
- [Idempotency-Key mashqi](backend/12-idempotency-lab.md)

## Ma’lumotlar bazasi

- [ERD, normalization va schema design](data/01-modeling.md)
- [Transaction, MVCC va locking](data/02-transactions-locks.md)
- [Index, EXPLAIN va query optimization](data/03-indexing.md)
- [Migration, partitioning va reporting](data/04-migrations-partitions.md)
- [PgBouncer, replication, Patroni va backup](data/05-ha-backup.md)
- [Npgsql, Dapper va EF Core](data/06-data-access.md)
- [Pool va PostgreSQL monitoringi](data/07-pgbouncer-monitoring.md)

## Integratsiyalar

- [Redis cache va consistency](integration/01-redis.md)
- [RabbitMQ, Outbox, Inbox va DLQ](integration/02-rabbitmq.md)
- [Telegram notification va alert routing](integration/03-telegram.md)
- [Timeout, retry, circuit breaker va bulkhead](integration/04-resilience.md)
- [MinIO, OpenSearch, Hangfire va SignalR](integration/05-storage-search-jobs.md)
- [Telegram va SMTP yetkazish](integration/06-notification-dispatch.md)
- [Fayllarni S3 va MinIO’ga arxivlash](integration/07-object-storage.md)

## Infratuzilma va yetkazib berish

- [Docker va Compose](devops/01-docker.md)
- [Kubernetes core: deployment, service, probes, network](devops/02-kubernetes.md)
- [Kubernetes bo‘yicha 25 ta maqola va amaliy mashq](devops/05-kubernetes-25.md)
- [KEDA, Cilium, Istio, MetalLB, Velero va policies](devops/03-advanced-kubernetes.md)
- [CI/CD, Helm, Argo CD va Terraform](devops/04-delivery.md)
- [Serverga o‘rnatish](../deployment.md)

## Monitoring, test va tiklash

- [Logs, metrics, traces va alerting](operations/01-observability.md)
- [Testing pyramid va performance](operations/02-testing.md)
- [Runbook, incident, SLO va disaster recovery](operations/03-incident.md)
- [Image imzosi va SBOM](operations/04-supply-chain.md)
- [Lokal testlar](operations/05-test-labs.md)
- [Muammoni topish va tuzatish](../troubleshooting.md)
- [Zaxira, migratsiya va tiklash](../OPERATIONS-UZ.md)

## Enterprise va standartlar

- [Hujjatlar, OCR va hisobotlar](../DOCUMENTS-UZ.md) · [Arxitektura atlasi](../architecture/hyperscale/README.md) · [Loyiha generatori](../../platform/README.md)
- [Backend](../enterprise/backend.md) · [PostgreSQL](../enterprise/database.md) · [Infratuzilma](../enterprise/infrastructure.md)
- [Dasturchi qo‘llanmasi](../enterprise/handbook.md) · [Texnologiya tanlash](../enterprise/technology-adoption.md)
- [Muhandislik standartlari](../standards/README.md) · [.NET versiyasini yangilash](../standards/dotnet-upgrade.md) · [Serverga tayyorlik](../standards/readiness.md)
