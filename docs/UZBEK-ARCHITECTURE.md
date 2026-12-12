# .NET shablon — arxitektura qo'llanmasi

## 1. Maqsad
Bu repository yangi loyihaga ko'chirib ishlatish uchun o'quv shablonidir. School Catalog — almashtiriladigan biznes misoli. Productionga chiqarishdan oldin security, test, backup va monitoring talablarini tekshiring.

## 2. Dependency direction
```mermaid
graph TD
 WebAPI --> Application
 WebAPI --> Infrastructure
 WebAPI --> Persistence
 Application --> Domain
 Infrastructure --> Application
 Persistence --> Application
 Worker --> Shared
```
| Qatlam | Nima qiladi | Nega kerak |
|---|---|---|
| Domain | Entity va biznes qoidalari | Frameworkdan mustaqil |
| Application | Use case va interface | Biznes oqimi testlanadi |
| Persistence | Npgsql, SQL, transaction | PostgreSQL tafsilotlari ajratiladi |
| Infrastructure | Redis va tashqi adapterlar | Texnologiyalarni almashtirish oson |
| WebAPI | Controller, DI, middleware, filter | HTTP transport |
| Worker | Outbox publisher va consumer | Background ishlar |
| Shared | Xabar contractlari | Servislar o'rtasida kelishuv |

## 3. Request lifecycle
Browser → NGINX → Controller → Application → Cache → Persistence → PostgreSQL.
Eski GET /api/schools Redis’da 30 soniyagacha saqlanadi. Angular ishlatadigan GET /api/v1/schools ro‘yxatni PostgreSQL’dan Dapper orqali sahifalab oladi.
POST: Domain tekshiradi, maktab va outbox bir transactionda yoziladi. Cache invalidation best effort. Worker eventni RabbitMQga publish qiladi, confirm oladi, DBda sent belgilaydi. Consumer processed_events ga idempotent INSERT qiladi, keyin ACK.
At-least-once delivery duplicate bo'lishi mumkin. Cache 30 soniyagacha eskirishi mumkin (parallel read/write race). Worker polling o'quv namunasi; productionda backoff, dead-letter, poison-message siyosati va monitoring kerak.

## 4. Har bir konfiguratsiya
- Directory.Build.props: barcha csproj uchun umumiy .NET target va nullable.
- Directory.Packages.props: NuGet versiyalarini bitta joyda boshqaradi.
- global.json: SDK tanlash. latestFeature .NET 10 patch/feature yangilanishiga ruxsat.
- Dockerfile: SDK bilan build, runtime bilan run, image kichikroq.
- docker-compose.yml: lokal servislarni bitta tarmoqda ishga tushiradi.
- ConfigMap: maxfiy bo'lmagan env; Secret: maxfiy qiymat. Base64 encryption emas.
- Deployment: replica, rolling update, restart. Service: pod IP o'zgarsa ham stable DNS.
- readinessProbe: trafik olishga tayyormi; livenessProbe: restart kerakmi.
- requests: scheduler rezervi; limits: maksimal resurs.
- HPA: CPU target asosida replica; metrics-server talab etiladi.
- PDB: voluntary disruption paytida minimal replica; barcha avariyadan himoya emas.
- Ingress: domain routing va TLS; controller talab etadi.
- Certificate: cert-manager sertifikat boshqaruvi; issuer kerak.
- ExternalSecret: secret store bilan sinxronizatsiya; operator kerak.
- NetworkPolicy: pod trafikini cheklaydi; CNI qo'llashi kerak.
- Kustomize: base + environment overlay; Helm: parametrli alternativ chart. Ikkalasini bir namespacega birgalikda qo'llamang.
- Argo CD: Gitdagi desired state bilan cluster holatini taqqoslaydi.
- Terraform: infratuzilmani deklarativ yaratadi. State maxfiy bo'lishi mumkin.
- Prometheus: metrics; Grafana: grafiklar; Tempo: trace; Loki: log storage; Collector: telemetry routing.
- CI: build/test; CD: tasdiqlangan image deploy; security scan: dependency auditi.

## 5. SQL
migrations — schema evolyutsiyasi; functions — reusable SQL; views — read model; indexes — query tezligi; seed — sintetik ma'lumot.
Compose init yangi DB volume uchun. [Baza arxitekturasi](database/ARCHITECTURE-UZ.md) barcha migratsiyalar va ularning tartibini ko‘rsatadi. Production’da alohida migration job va tarixni yuriting.

## 6. Yangi loyiha yaratish
1. Repo fork/clone yoki GitHub Settings orqali Template repository belgilang.
2. Demo.* nomlarini IDE refactor bilan almashtiring: namespace, project, solution, Docker entrypoint, CI path.
3. School entity, repository, controller, Angular sahifani biznesga moslang.
4. .env.example va config contractlarni tekshiring; haqiqiy secret commit qilmang.
5. dotnet build Demo.sln, docker compose config, docker compose up --build -d, bash scripts/smoke.sh.
6. Registryga image push, staging test, keyin production review.
7. Auth/RBAC, rate limit, audit log, backup restore, security scan, load testni real talabga mos qo'shing.
