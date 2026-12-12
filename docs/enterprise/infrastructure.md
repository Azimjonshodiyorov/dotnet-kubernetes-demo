# Advanced Kubernetes & optional infrastructure

## 1. Core va optional
```mermaid
flowchart TD
 Core[API / Worker / PostgreSQL] --> Cache[Redis]
 Core --> Broker[RabbitMQ]
 Core --> Gateway[Ingress / Gateway]
 Broker -. optional consumer autoscaling .-> KEDA
 Gateway -. optional .-> Mesh[Istio / Cilium]
 Core -. optional .-> Storage[MinIO]
 Core -. optional .-> Search[OpenSearch]
 Core -. optional .-> Jobs[Hangfire / Quartz]
 Core -. optional .-> Realtime[SignalR]
 Core --> Telemetry[Prometheus / Grafana / Tempo / Loki]
```
Core ishlashi uchun barcha optional toolni o'rnatish shart emas. Har biri mustaqil lifecycle, credential, RAM/CPU, patch va on-call mas'uliyat olib keladi.

| Tool | Nima uchun | Qachon |
|---|---|---|
| KEDA | Queue/event autoscale | Consumer backlog o'ssa |
| Istio | mTLS, traffic policy | Katta service-to-service tarmoq |
| Cilium | CNI/eBPF network policy | Cluster network talabiga mos |
| MetalLB | Bare-metal LoadBalancer | Cloud LB bo'lmasa |
| Velero | Kubernetes resource/PV backup | DR plan |
| Longhorn | Distributed block storage | Node storage replication kerak |
| Kyverno | Admission policies | Security baseline |
| Chaos Mesh | Controlled fault testing | Staging, approval bilan |
| Reloader | Config change rollout | Config env orqali o'qilsa |
| k9s / Headlamp | Cluster management | RBAC read-onlydan boshlang |
| MinIO | S3 object storage | Fayl/document |
| OpenSearch | Full-text indexing | PostgreSQL search yetarli bo'lmasa |
| Hangfire / Quartz | Scheduled jobs | Recurring business task |
| SignalR | Push updates | Real-time UI |
| Harbor | Private OCI registry | On-prem image governance |
| Dapr | Distributed building blocks | Teamga operatsion foyda bersa |
| Backstage | Developer portal | Ko'p servis/jamoa |

## 2. KEDA
[Example](../../k8s/optional/keda/scaledobject.yaml). Faqat alohida RabbitMQ consumer workload uchun. Hozirgi worker outbox publisher va consumer birga: queue nol bo'lganda uni scale-to-zero qilish yangi DB eventlarni to'xtatadi. Avval rollarni ajrating. Secret URI, KEDA operator va queue kerak. HPA va KEDA bir deploymentni birga boshqarmasin.

## 3. Bare metal / security
[MetalLB example](../../k8s/optional/metallb/address-pool.yaml): IP range faqat network administrator tasdiqlagan bo'sh subnetdan. [Kyverno example](../../k8s/optional/kyverno/disallow-privileged.yaml): audit mode bilan boshlang, keyin enforce. Cilium/Longhorn/Istio/Velero install cluster version, storage va network talabiga bog'liq; universal apply bermaymiz. Namespace isolation, RBAC, resource quotas, Pod Security Admission, backup restore, TLS va secret rotationni tasdiqlang.

## 4. Optional services
[Compose lab](../../docker/optional/compose.yaml) MinIO va OpenSearch uchun opt-in local config. Host ports localhostda. OpenSearch security yoqilgan, local initial admin password environment orqali. Image pinlarni security reviewdan o'tkazing. MinIO va OpenSearch adapterlari hali APIga ulanmagan. Hangfire/Quartz, SignalR, Harbor, Dapr, Backstage ushbu qo'llanmada tanlash mezonlari bilan berilgan, ishlaydigan integration emas.

## 5. Fault tolerance
```mermaid
stateDiagram-v2
 [*] --> Closed
 Closed --> Open: failure threshold
 Open --> HalfOpen: cooldown
 HalfOpen --> Closed: probe success
 HalfOpen --> Open: probe failure
```
Retry vaqtinchalik xatoga; exponential backoff + jitter; timeout har urinish va jami budget; circuit breaker takroriy xatoni to'xtatadi; bulkhead concurrency izolatsiyasi; fallback biznesga mos; DLQ poison message; graceful shutdown Kubernetes termination grace bilan mos. POST yoki non-idempotent operationni ko'r-ko'rona retry qilmang. Demo named client opt-in; broker worker reconnect qiladi, lekin to'liq DLQ/retry policy hali yo'q.
