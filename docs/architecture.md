# So‘rovdan hisobotgacha

~~~mermaid
flowchart LR
  UI[Angular] --> N[NGINX] --> API[ASP.NET Core]
  UI -. PKCE .-> ID[Keycloak]
  API --> R[Redis]
  API --> B[PgBouncer] --> P[(PostgreSQL)]
  P --> O[OutboxWorker] --> Q[RabbitMQ]
  Q --> C[Consumer] --> P
  P --> W[AnalyticsWorker] --> CH[(ClickHouse)]
  API --> CH
  API -. arxiv .-> S[MinIO yoki S3]
  API --> T[OTel Collector]
  O --> T
  T --> L[Loki]
  T --> D[Tempo]
  M[Prometheus] --> API
  G[Grafana] --> M
  G --> L
  G --> D
~~~

## Bitta maktab yaratish

1. [Angular](../frontend/Demo.Angular/src/catalog/catalog.component.ts) `POST /api/v1/schools` bilan `Idempotency-Key` yuboradi. [Interceptor](../frontend/Demo.Angular/src/auth/auth-session.ts) access tokenni faqat o‘z originidagi API uchun qo‘shadi.
2. [Program.cs](../src/Demo.WebAPI/Program.cs) request ID, audit, HTTP metrika, xatolar, autentifikatsiya, limit va avtorizatsiyani ulaydi. Kirish yoqilganida yozish uchun `schools.write` va `sub` kerak.
3. [Persistence](../src/Demo.Persistence/Features/Schools/IdempotentSchoolCreator.cs) validatorni chaqiradi. Kalit, maktab, outbox va qayta beriladigan javob bir tranzaksiyada saqlanadi. Trigger `analytics_pending` yozuvini yaratadi. Commitdan keyin Redis ro‘yxati bekor qilinadi.
4. [OutboxWorker](../src/Demo.Worker/Services/OutboxWorker.cs) qatorni `SKIP LOCKED` bilan oladi. Broker tasdiqlagach `sent_at` yoziladi. Consumer hodisa ID sini `processed_events` da takrorlamaydi va `notification_outbox` yaratadi. Baza yozuvi muvaffaqiyatli bo‘lgach ACK beradi.
5. [AnalyticsWorker](../src/Demo.Worker/Services/AnalyticsWorker.cs) alohida navbatdan ClickHouse’ni yangilaydi. Katalog yozuvi tayyor bo‘lganida hisobot biroz ortda qolishi mumkin.

## O‘qish yo‘lini tanlash

| Manzil | Ma’lumot manbasi | Farqi |
|---|---|---|
| `GET /api/v1/schools` | Dapper + PostgreSQL | Nom yoki hudud, `page`, `pageSize`, `descending`, `hasMore` |
| `GET /api/schools` | Redis → PostgreSQL | Umumiy ro‘yxat, 30 soniyalik TTL. Katta jadval uchun sahifali yo‘lni tanlang |
| `POST /api/catalog/search` | PostgreSQL full text, teg, pgvector | Matn yoki 768 o‘lchamli tayyor vektor. Embedding modeli alohida |
| `GET /api/catalog/notifications` | `catalog_notifications` | Oxirgi 10 ta umumiy hodisa |
| `GET /api/catalog/regions` | ClickHouse | Hududlar kesimida 100 tagacha satr |
| `/mcp` | `catalog_help` | Matnli yordam qidiruvi, o‘qish ruxsati |
| `/api/enterprise/*` | EnterpriseStore + PostgreSQL | Tenant, a’zolik, rol va tranzaksiya |

## Kod chegaralari

Domain invariantlarni, Application DTO va interfeyslarni, Persistence SQL va tranzaksiyani, Infrastructure Redis va tashqi adapterlarni saqlaydi. WebAPI HTTP va DI uchun, Worker fon vazifalari uchun javobgar. Shared servislararo xabar shaklini beradi. [CatalogController](../src/Demo.WebAPI/Controllers/Catalog/CatalogController.cs) kichik qidiruv va hisobot so‘rovlarini bevosita bajaradi. Boshqa loyihaga mustaqil ko‘chiriladigan use case uchun [Schools](../src/Demo.Application/Features/Schools/Schools.cs) va [ISchoolRepository](../src/Demo.Application/Features/Schools/ISchoolRepository.cs) juftligidan boshlang.

[Baza ERD](database/ARCHITECTURE-UZ.md) · [Yangi modul](START-UZ.md) · [Fayllar](FILE-GUIDE.md) · [Muammo topish](troubleshooting.md)
