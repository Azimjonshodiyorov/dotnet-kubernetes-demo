# Ma’lumotlar bazasi arxitekturasi

Maktab qo‘shilganda API ma’lumotni PostgreSQL’ga saqlaydi. RabbitMQ xabarlari va ClickHouse hisoboti keyinroq yangilanadi. Tashkilotlar, hujjatlar va shaxsiy xabarlar esa alohida `enterprise` sxemasida yuritiladi. Katalog umumiy, `schools` jadvalida `tenant_id` yo‘q.

| Nimani topmoqchisiz? | Bo‘lim |
|---|---|
| Yangi maktab qayerlarga yoziladi? | [Katalog va navbatlar](#katalog) |
| Kim qaysi tashkilotda nimalarni ko‘ra oladi? | [Tashkilotlar va hujjatlar](#enterprise) · [Ruxsatlar](#ruxsatlar) |
| Qaysi indeks qaysi so‘rovga yordam beradi? | [Indekslar, funksiya va triggerlar](#indekslar) |
| Hududlar hisoboti qanday yangilanadi? | [ClickHouse](#clickhouse) |
| Yangi baza yaratish, mavjud bazani yangilash yoki nosozlikni topish | [Lokal muhit](#lokal) · [Diagnostika](#diagnostika) |
| Yangi biznes modulini qanday qo‘shaman? | [Kengaytirish va ixtiyoriy misollar](#kengaytirish) |

Asosiy manba — [SQL migratsiyalar](../../database/migrations/). Ular PostgreSQL’da **20 ta jadval** (`public` da 8 ta, `enterprise` da 12 ta), bitta view, ikkita trigger, ularning ikkita funksiyasi va uchta identity sequence yaratadi. ClickHouse’da [bitta jadval](../../database/clickhouse/catalog.sql) bor. [EF Core konteksti](../../src/Demo.Persistence/Contexts/DemoDbContext.cs) faqat `schools` ni xaritalaydi.

`?` — ustun `NULL` qabul qiladi. Qolgan ustunlar `NOT NULL`. `=` dan keyin SQL standart qiymati ko‘rsatilgan. `identity` deganda `GENERATED ALWAYS AS IDENTITY` tushuniladi. `PK` — birlamchi kalit, `UQ` — takrorlanmas kalit, `FK` — tashqi kalit. Bir nechta ustun qavsda berilsa, ular birgalikda bitta kalitni tashkil qiladi.

<a id="katalog"></a>
## 1. Katalog va navbatlar

Uzluksiz chiziq FK ni bildiradi. Uzuq chiziqlar ID yoki JSON orqali mantiqiy bog‘lanishlarni ko‘rsatadi. Masalan, `outbox.id` hodisa ID si, `outbox.payload` ichidagi `Id` esa maktab ID si.

~~~mermaid
erDiagram
    schools ||--o| analytics_pending : "id = school_id"
    schools ||..o{ outbox : "payload.Id"
    schools ||..o{ idempotency_requests : "response_json.Id"
    outbox ||..o| processed_events : "MessageId"
    processed_events ||..o| notification_outbox : "id"
    schools {
        uuid id PK
        text name
        text region
    }
    analytics_pending {
        uuid school_id PK,FK
        timestamptz queued_at
    }
    outbox {
        uuid id PK
        jsonb payload
        timestamptz sent_at
    }
    processed_events {
        uuid id PK
        jsonb payload
    }
    notification_outbox {
        uuid id PK
        integer attempts
        timestamptz sent_at
    }
    idempotency_requests {
        text actor PK
        text operation PK
        text request_key PK
    }
~~~

`knowledge` va `request_audit` jadvallarida boshqa jadvallarga FK yo‘q. Diagrammalarda asosiy maydonlar, quyidagi jadvallarda barcha ustunlar keltirilgan.

| `public` jadvali | Ustunlar va standart qiymatlar | Kalitlar va cheklovlar |
|---|---|---|
| `schools` | `id uuid`, `name text`, `region text` | PK `id`. Hudud matn sifatida saqlanadi. Bir xil nom yoki hududga ruxsat bor. |
| `outbox` | `id uuid`, `payload jsonb`, `created_at timestamptz = now()`, `sent_at timestamptz?`, `attempts integer = 0` | PK `id`. `sent_at IS NULL` bo‘lsa nashr hali qayd etilmagan. |
| `processed_events` | `id uuid`, `payload jsonb`, `processed_at timestamptz = now()` | PK `id`. Bir hodisa qayta yetib kelsa ikkinchi yozuv yaratilmaydi. |
| `notification_outbox` | `id uuid`, `attempts integer = 0`, `next_attempt_at timestamptz = now()`, `sent_at timestamptz?`, `delivered_providers text[] = '{}'` | PK `id`. Oxirgi maydonni [008](../../database/migrations/008_notification_delivery.sql) qo‘shadi. |
| `analytics_pending` | `school_id uuid`, `queued_at timestamptz = now()` | PK va FK `school_id → schools.id ON DELETE CASCADE`. Maktabga ko‘pi bilan bitta kutilayotgan yozuv. |
| `knowledge` | `id bigint identity`, `question text`, `answer text`, `tags text[] = '{}'`, `embedding vector(768)?` | PK `id`, UQ `question`. Savol va javob `btrim` dan so‘ng bo‘sh bo‘la olmaydi. |
| `request_audit` | `id bigint identity`, `actor text?`, `method text`, `route text`, `status_code integer`, `trace_id text`, `occurred_at timestamptz = now()` | PK `id`. Actor va trace tashqi identifikatorlar. |
| `idempotency_requests` | `actor text`, `operation text`, `request_key text`, `request_hash text`, `response_json jsonb?`, `status_code integer?`, `expires_at timestamptz` | PK `(actor, operation, request_key)`. Boshqa foydalanuvchi shu kalitni mustaqil ishlatishi mumkin. |

### Maktab qo‘shilganda

~~~mermaid
flowchart LR
    API["POST maktab"] --> TX
    subgraph TX["PostgreSQL · bitta tranzaksiya"]
        S[schools] -->|school_insert| P[analytics_pending]
        O[outbox]
        I["idempotency_requests · faqat v1"]
    end
    O -->|Worker| R[RabbitMQ]
    R --> C[processed_events]
    C --> V[catalog_notifications]
    C --> N[notification_outbox]
    N -->|ixtiyoriy| T[Telegram yoki SMTP]
    P -->|AnalyticsWorker| H[(ClickHouse)]
~~~

1. [Oddiy POST](../../src/Demo.Persistence/Features/Schools/PostgresSchools.cs) maktab va hodisani bitta tranzaksiyada yozadi. [V1 POST](../../src/Demo.Persistence/Features/Schools/IdempotentSchoolCreator.cs) qo‘shimcha ravishda `Idempotency-Key` va buyruqning SHA-256 xeshini tekshiradi. Bir xil kalit va mazmun oldingi natijani qaytaradi. Mazmun farq qilsa API `409` beradi. `expires_at` muddati o‘tgan satrni o‘zi o‘chirmaydi. [Tozalash namunasi](../../database/examples/idempotency_cleanup.sql) bajarilgach shu kalitni qayta ishlatish yangi yozuv yaratishi mumkin.
2. [OutboxWorker](../../src/Demo.Worker/Services/OutboxWorker.cs) `FOR UPDATE SKIP LOCKED` orqali bitta navbat satrini oladi. Broker tasdiqlagach `sent_at` va `attempts` ni yangilaydi. Tasdiq bilan commit oralig‘ida uzilish bo‘lsa, xabar takror kelishi mumkin. `attempts` bu yerda barcha tarmoq xatolarini sanamaydi.
3. Iste’molchi `MessageId` ni `processed_events.id` ga yozadi. Yangi ID uchungina `notification_outbox` yaratiladi. Ikkala yozuv bitta SQL amali bilan saqlangach brokerga ACK ketadi. Noto‘g‘ri xabar `.dead` navbatiga yuboriladi.
4. [NotificationWorker](../../src/Demo.Worker/Services/NotificationWorker.cs) yoqilgan bo‘lsa, muddati kelgan xabarni yetkazadi. Saqlangan `delivered_providers` ro‘yxatidagi kanallar keyingi urinishda o‘tkazib yuboriladi. Beshinchi muvaffaqiyatsiz urinishdan keyin yozuv navbatda qoladi. Tashqi yuborish va SQL commit mustaqil bo‘lgani sababli takroriy yuborish ehtimoli bor.

`schools` ga to‘g‘ridan-to‘g‘ri `INSERT` qilinganda analitika triggeri ishlaydi. `outbox` yozuvini esa API yaratadi. Shu sababli SQL seed yozuvlarini katalog xabarlari lentasida ko‘rmaslik mumkin.

[Redis](../../src/Demo.Infrastructure/Features/Schools/CachedSchools.cs) umumiy ro‘yxatning vaqtinchalik nusxasini saqlaydi. [Dapper](../../src/Demo.Persistence/Features/Schools/SchoolReadService.cs) sahifali so‘rovni bazadan o‘qiydi. [HTTP auditi](../../src/Demo.WebAPI/Middlewares/RequestAuditMiddleware.cs) POST, PUT, PATCH va DELETE so‘rovlarining metama’lumotini yozadi. Audit xatosi biznes tranzaksiyasini bekor qilmaydi.

<a id="enterprise"></a>
## 2. Tashkilotlar va hujjatlar

`tenant` — ma’lumotlari ajratilgan mijoz. Bir mijoz ichida bir nechta `organization` bo‘lishi mumkin. A’zo va hujjat bevosita mijozga tegishli. Ularni `organization` bilan bog‘laydigan FK yo‘q.

### Mijoz va boshqaruv

~~~mermaid
erDiagram
    tenant ||--o{ member : "tenant_id"
    tenant ||--o{ organization : "tenant_id"
    tenant ||--o| quota : "tenant_id"
    tenant ||--o{ setting : "tenant_id"
    tenant ||--o{ audit : "tenant_id"
    tenant ||--o{ stored_file : "tenant_id"
    tenant ||--o{ integration_event : "tenant_id"
    tenant ||--o{ job : "tenant_id"
    member ||..o{ audit : "actor"
    quota ||..o{ stored_file : "file_used_bytes"
~~~

Quyidagi guruhda har bir jadvalning `tenant_id uuid` ustuni `enterprise.tenant(id)` ga FK. `tenant` ning o‘zi bundan mustasno. Ushbu FK lar uchun avtomatik o‘chirish belgilanmagan.

| `enterprise` jadvali | Ustunlar | Kalitlar va qoidalar |
|---|---|---|
| `tenant` | `id uuid`, `name varchar(200)`, `active boolean = true` | PK `id`. Faol bo‘lmasa API a’zolarga ruxsat bermaydi. |
| `member` | `tenant_id uuid`, `subject varchar(200)`, `display_name varchar(200)`, `role varchar(20)`, `active boolean = true` | PK `(tenant_id, subject)`. Rol `admin`, `editor` yoki `viewer`. `subject` identifikatsiya xizmatidagi `sub` bilan aynan mos kelishi kerak. |
| `organization` | `tenant_id uuid`, `id uuid`, `name varchar(200)` | PK `(tenant_id, id)`, UQ `(tenant_id, name)`. Bir xil nom boshqa mijozga ruxsat etiladi. |
| `quota` | `tenant_id uuid`, `document_limit integer = 10000`, `document_count integer = 0`, `file_limit_bytes bigint = 104857600`, `file_used_bytes bigint = 0` | PK `tenant_id`. Hujjat limiti 1–1 000 000, fayl limiti 1 baytdan 1 TiB gacha. Hisoblagichlar manfiy bo‘la olmaydi. |
| `setting` | `tenant_id uuid`, `key varchar(100)`, `value varchar(100)` | PK `(tenant_id, key)`. `locale` → `uz/ru/en`, `reports.enabled` → `true/false`. Bu qiymatlar matn. |
| `audit` | `tenant_id uuid`, `id bigint identity`, `actor varchar(200)`, `action varchar(100)`, `created_at timestamptz = now()` | PK `(tenant_id, id)`. `actor` mantiqan a’zoning `subject` qiymati. FK yo‘q. |
| `stored_file` | `tenant_id uuid`, `id uuid`, `name varchar(200)`, `data bytea`, `created_at timestamptz = now()` | PK `(tenant_id, id)`. `octet_length(data)` 1–1 048 576 bayt. |
| `integration_event` | `tenant_id uuid`, `id uuid`, `event_key varchar(128)`, `payload jsonb`, `created_at timestamptz = now()` | PK `(tenant_id, id)`, UQ `(tenant_id, event_key)`. `payload` JSON obyekt bo‘lishi shart. |
| `job` | `tenant_id uuid`, `id uuid`, `kind varchar(50)`, `status varchar(20) = 'pending'`, `created_at timestamptz = now()`, `completed_at timestamptz?`, `result jsonb?` | PK `(tenant_id, id)`. Faqat `summary` vazifasi, holati `pending` yoki `completed`. |

### Hujjat, tarix va shaxsiy xabar

~~~mermaid
erDiagram
    tenant ||--o{ document : "tenant_id"
    member ||--o{ document : "tenant_id + created_by"
    member o|--o{ document : "tenant_id + decided_by"
    document ||--o{ document_history : "tenant_id + document_id"
    member ||--o{ document_history : "tenant_id + actor"
    tenant ||--o{ notification : "tenant_id"
    member ||--o{ notification : "tenant_id + recipient"
    quota ||..o{ document : "document_count"
~~~

| `enterprise` jadvali | Ustunlar | Kalitlar va qoidalar |
|---|---|---|
| `document` | `tenant_id uuid`, `id uuid`, `title varchar(200)`, `created_by varchar(200)`, `status varchar(20) = 'draft'`, `version integer = 1`, `decided_by varchar(200)?`, `created_at timestamptz = now()` | PK `(tenant_id, id)`. FK `tenant_id → tenant.id`. `created_by` va `decided_by` har biri `tenant_id` bilan birga `member(tenant_id, subject)` ga FK. `version > 0`. |
| `document_history` | `tenant_id uuid`, `document_id uuid`, `version integer`, `status varchar(20)`, `actor varchar(200)`, `created_at timestamptz = now()` | PK `(tenant_id, document_id, version)`. FK `(tenant_id, document_id) → document(tenant_id, id)` va `(tenant_id, actor) → member(tenant_id, subject)`. Mijozga shu ikki kalit orqali bog‘lanadi. |
| `notification` | `tenant_id uuid`, `id uuid`, `recipient varchar(200)`, `message varchar(1000)`, `created_at timestamptz = now()`, `read_at timestamptz?` | PK `(tenant_id, id)`. FK `tenant_id → tenant.id` va `(tenant_id, recipient) → member(tenant_id, subject)`. `read_at IS NULL` — o‘qilmagan. |

~~~mermaid
stateDiagram-v2
    [*] --> draft
    draft --> submitted: Muallif yuboradi
    submitted --> approved: Boshqa administrator tasdiqlaydi
    submitted --> rejected: Boshqa administrator rad etadi
~~~

`document` va `document_history` jadvallarida `CHECK` holatni diagrammadagi to‘rtta qiymat bilan cheklaydi. [Workflow SQL](../../src/Demo.Persistence/Features/Enterprise/WorkflowQueries.cs) muallif, joriy holat va `version` ni tekshiradi. Har o‘tishda versiya oshadi. Eski versiya yoki noto‘g‘ri o‘tish `409` qaytaradi. Muallif administrator bo‘lsa ham o‘z hujjatini tasdiqlay olmaydi. [Tarix triggeri](../../database/migrations/007_enterprise_module_limits.sql) o‘zgarishni shu tranzaksiyada saqlaydi.

### Qaysi qoidani qayerdan o‘zgartirish kerak?

| Amal | Xatti-harakat va kod |
|---|---|
| Hujjat yoki fayl yaratish | Bitta SQL amali avval `quota` qatorini limit ichida yangilaydi, keyin yozuv yaratadi. Kvota qatori yo‘q bo‘lsa ham `409` qaytadi. [Hujjat](../../src/Demo.Persistence/Features/Enterprise/WorkflowQueries.cs) · [Fayl](../../src/Demo.Persistence/Features/Enterprise/IntegrationQueries.cs) |
| Faylni o‘chirish va arxivlash | Administrator o‘chirsa ishlatilgan baytlar kamayadi. [Arxivlash](../../src/Demo.WebAPI/Controllers/Enterprise/FilesController.cs) S3 yoki MinIO’ga `enterprise/{tenantId}/files/{fileId}` kaliti bilan nusxa yozadi. SQL’da `ArchiveFileRequested` ruxsat berilgan urinishni bildiradi. Yetkazilganlik HTTP javobidan aniqlanadi. Bazadan o‘chirish arxiv nusxasiga ta’sir qilmaydi. |
| Xabarlar | [Shaxsiy xabar](../../src/Demo.Persistence/Features/Enterprise/NotificationsQueries.cs) faqat tegishli `recipient` uchun. [Katalog lentasi](../../src/Demo.WebAPI/Controllers/Catalog/CatalogController.cs) umumiy. `public.notification_outbox` tashqi kanallar navbati. |
| Integratsiya | [Kirish hodisasi](../../src/Demo.Persistence/Features/Enterprise/IntegrationQueries.cs) bir xil kalit va bir xil `jsonb` bilan takrorlansa oldingi ID qaytadi. Mazmun farq qilsa `409`. |
| Hisobot | [EnterpriseJobs](../../src/Demo.Worker/Services/Enterprise/EnterpriseJobs.cs) bitta `pending` yozuvni bloklab, shu mijozdagi tashkilot va hujjatlar sonini `result` ga yozadi. `reports.enabled=false` bo‘lsa API hisobot, vazifalar ro‘yxati va yangi vazifaga ruxsat bermaydi. Oldindan navbatga qo‘yilgan vazifalar alohida bajariladi. |
| Sozlamalar, import va qidiruv | [Boshqaruv](../../src/Demo.Persistence/Features/Enterprise/AdministrationQueries.cs) va [ma’lumot so‘rovlari](../../src/Demo.Persistence/Features/Enterprise/DataQueries.cs) barcha natijalarni `tenant_id` bilan cheklaydi. |

<a id="ruxsatlar"></a>
## 3. Ruxsatlar va mijozlarni ajratish

~~~mermaid
sequenceDiagram
    participant A as API
    participant S as EnterpriseStore
    participant P as PostgreSQL
    A->>S: tenant_id, sub, amal
    S->>P: BEGIN va set_config(..., true)
    S->>P: Ishchi rol, faol mijoz va a’zoni tekshirish
    P-->>S: member.role
    S->>P: Ruxsatli amal va zarur audit
    S->>P: COMMIT
    S-->>A: Natija
~~~

1. [EnterpriseControllerBase](../../src/Demo.WebAPI/Controllers/Enterprise/EnterpriseControllerBase.cs) tasdiqlangan foydalanuvchining yagona `sub` va `tenant_id` qiymatlarini oladi. Faqat Development, `Enterprise:LocalLab=true` va autentifikatsiya o‘chiq bo‘lganda mahalliy `lab-admin` ishlatiladi.
2. [EnterpriseSecurity](../../src/Demo.Persistence/Features/Enterprise/EnterpriseSecurity.cs) tranzaksiya doirasida `set_config('enterprise.tenant_id', …, true)` bajaradi. `COMMIT` yoki `ROLLBACK` dan keyin bu qiymat keyingi so‘rovga o‘tmaydi. PgBouncer transaction pooling bilan ham tenant konteksti har bir tranzaksiyada yangidan beriladi.
3. [EnterpriseStore](../../src/Demo.Persistence/Features/Enterprise/EnterpriseStore.cs) faol mijoz va faol a’zoni qidiradi, a’zo qatorini `FOR SHARE` bilan ushlab turadi. `viewer` ko‘radi va o‘z xabarini o‘qilgan qiladi, `editor` qo‘shimcha ravishda tashkilot, hujjat va fayl yozadi. `admin` a’zolar, limitlar, sozlamalar, qarorlar, arxiv, integratsiya va auditni boshqaradi. Ruxsat yetishmasa `403` qaytadi.
4. Yozuv va `enterprise.audit` bitta tranzaksiyada saqlanadi. Xatoda tranzaksiya bekor qilinadi. Bu audit `public.request_audit` dagi HTTP metama’lumotidan alohida.

[006](../../database/migrations/006_enterprise_rls.sql) va [007](../../database/migrations/007_enterprise_module_limits.sql) `enterprise` dagi 12 jadvalga `ENABLE ROW LEVEL SECURITY` va `FORCE ROW LEVEL SECURITY` qo‘llaydi. `tenant_scope` siyosati `enterprise_api` uchun o‘qishda `USING`, yozishda `WITH CHECK` orqali `tenant.id` yoki qolgan jadvallardagi `tenant_id` ni tranzaksiya qiymatiga solishtiradi. Kontekst bo‘sh bo‘lsa ushbu rol satr ko‘rmaydi.

| PostgreSQL roli | Ruxsat |
|---|---|
| `enterprise_api` | Sxemada `USAGE`, jadvallarda `SELECT`, sequence’larda `USAGE`. `member`, `organization`, `quota`, `document`, `notification`, `setting`, `integration_event`, `job`, `stored_file` uchun `INSERT, UPDATE`. `audit` va `document_history` uchun qo‘shimcha `INSERT`. `DELETE` faqat `stored_file` uchun. |
| `enterprise_jobs` | Sxemada `USAGE`. `worker_read` tashkilot va hujjatlarni barcha mijozlar bo‘yicha o‘qishga ruxsat beradi. `worker_jobs` navbatni ko‘rishga ruxsat beradi. `job` da faqat `status`, `completed_at` va `result` ustunlari yangilanadi. |

Ikkalasi `NOLOGIN` guruh rollari. Development tashqarisida API uchun `ConnectionStrings__Enterprise`, Worker uchun `ConnectionStrings__EnterpriseJobs` orqali ajratilgan loginlar ishlatiladi. API tekshiruvi `SUPERUSER`, `BYPASSRLS`, `CREATEROLE`, boshqa ishchi rolga a’zolik va jadval egasi huquqlarini rad etadi. [Lokal Compose](../../docker-compose.yml) dagi `demo` ma’muriy ulanishi RLS ni chetlab o‘ta oladi. Izolyatsiyani [RLS testi](../../tests/Demo.IntegrationTests/Enterprise/EnterpriseRlsTests.cs) va [mijozlararo amallar](../../tests/Demo.IntegrationTests/Enterprise/EnterpriseStoreTests.cs) bilan ko‘ring.

<a id="indekslar"></a>
## 4. Indekslar, funksiyalar va view

Yuqorida ko‘rsatilgan har bir PostgreSQL PK va UQ uchun yagona B-tree indeks mavjud. Quyidagi qo‘shimcha indekslar migratsiyalarda alohida e’lon qilingan. Turi ko‘rsatilmasa B-tree ishlatiladi.

| Indeks | Jadval, ustunlar va shart | Vazifa |
|---|---|---|
| `ix_schools_region` | `schools(region)` | Hudud bo‘yicha tenglik |
| `ix_schools_order` | `schools(name, id)` | Bir xil nomlarni ID orqali barqaror tartiblash |
| `ix_schools_name_trgm` va `ix_schools_region_trgm` | `schools` da alohida GIN `name gin_trgm_ops` va `region gin_trgm_ops` | `pg_trgm` yordamida `LIKE` yoki `ILIKE` bilan matn bo‘lagini qidirish |
| `ix_outbox_pending` | `outbox(created_at, id) WHERE sent_at IS NULL` | Nashr qilinmagan hodisalar |
| `processed_recent` | `processed_events(processed_at DESC, id)` | Katalogning oxirgi xabarlari |
| `analytics_order` | `analytics_pending(queued_at, school_id)` | Eng eski analitika yozuvlari |
| `knowledge_tags` | `knowledge`, GIN `tags` | Teg orqali filtrlash |
| `knowledge_words` | `knowledge`, GIN `to_tsvector('simple', question)` | Savol so‘zlari bo‘yicha qidirish |
| `knowledge_cosine` | `knowledge`, HNSW `embedding vector_cosine_ops` | Kosinus masofasi bo‘yicha vektor qidiruvi |
| `ix_request_audit_occurred_at` | `request_audit(occurred_at)` | Audit vaqt oralig‘i |
| `ix_idempotency_expiry` | `idempotency_requests(expires_at)` | Muddati tugagan kalitlar |
| `ix_notification_pending` | `notification_outbox(next_attempt_at, id) WHERE sent_at IS NULL AND attempts < 5` | Tashqi yetkazish uchun navbat |
| `ix_enterprise_notification_recipient` | `enterprise.notification(tenant_id, recipient, id)` | A’zo xabarlari |
| `ix_enterprise_notification_unread` | `enterprise.notification(tenant_id, recipient, id) WHERE read_at IS NULL` | O‘qilmagan xabarlar soni |
| `ix_enterprise_job_pending` | `enterprise.job(created_at, tenant_id, id) WHERE status='pending'` | Worker oladigan keyingi vazifa |
| `ix_enterprise_document_status` | `enterprise.document(tenant_id, status, id)` | Hujjatlarni mijoz va holat bo‘yicha tanlash |

| Baza obyekti | Vazifasi |
|---|---|
| `public.school_insert` → `public.enqueue_school()` | `schools` ga har bir `INSERT` dan so‘ng `NEW.id` ni `analytics_pending` ga yozadi. [003_catalog](../../database/migrations/003_catalog.sql) eski maktablarni ham navbatga qo‘yadi. |
| `enterprise.document_history` → `enterprise.record_document_history()` | `document` qatori yaratilganda yoki `status` bo‘yicha `UPDATE` qilinganda versiya, holat va `coalesce(decided_by, created_by)` ni tarixga yozadi. [007](../../database/migrations/007_enterprise_module_limits.sql) ilgari yaratilgan hujjatlarning o‘sha paytdagi holatini saqlaydi. |
| `public.catalog_notifications` | `processed_events` dan `payload ? 'Name'` shartiga mos `id uuid`, `name text?`, `region text?`, `processed_at timestamptz` ni qaytaradi. `Name` va `Region` registrga sezgir JSON kalitlari. |
| `public.knowledge_id_seq`, `public.request_audit_id_seq`, `enterprise.audit_id_seq` | `id bigint identity` qiymatlarini beradi. `enterprise.audit` raqamlari butun jadval bo‘yicha yaratiladi. Bir mijoz ichida raqamlar uzluksiz bo‘lishi shart emas. |

[Katalog qidiruvi](../../src/Demo.WebAPI/Controllers/Catalog/CatalogController.cs) eng ko‘pi bilan 5 ta javob beradi. Vektor berilmasa `simple` matn qidiruvi ishlaydi. `embedding` uchun nolga teng bo‘lmagan, 768 ta chekli sonli vektor kerak. Yangi bazadagi savollarning vektori `NULL`. Vektorli qidiruv uchun savol va so‘rovni bir xil model bilan kodlang.

<a id="clickhouse"></a>
## 5. ClickHouse va hisobotlarni qayta to‘ldirish

[`school_catalog`](../../database/clickhouse/catalog.sql) jadvalining ustunlari `id UUID` va `region String`. Ikkalasi ham majburiy. `ENGINE = ReplacingMergeTree ORDER BY id`. Bu yerda PostgreSQL bilan FK yo‘q. `id` mantiqan `schools.id` ga mos keladi.

~~~mermaid
flowchart LR
    DB[(schools)] -->|AFTER INSERT| Q[(analytics_pending)]
    Q -->|500 tagacha| W[AnalyticsWorker]
    W -->|JSONEachRow| CH[(school_catalog)]
    CH -->|Muvaffaqiyat| W
    W -->|Yuborilgan ID larni olib tashlaydi| Q
    CH -->|FINAL va GROUP BY region| API["GET /api/catalog/regions"]
~~~

[AnalyticsWorker](../../src/Demo.Worker/Services/AnalyticsWorker.cs) ClickHouse tasdiqlagandan keyingina navbatni tozalaydi. Uzilish sababli bir ID bir necha bor yozilishi mumkin. [Hisobot](../../src/Demo.WebAPI/Controllers/Catalog/CatalogController.cs) `FINAL` bilan o‘qib, eng ko‘p maktabga ega 100 ta hududni qaytaradi. PostgreSQL hali ham asosiy manba.

Yangi yoki ma’lumoti yetishmayotgan **lokal** ClickHouse jadvalini to‘ldirish uchun mavjud maktablarni qayta navbatga qo‘ying. Avval `school_catalog` yaratilib, Worker’da `Analytics__Url` sozlangan bo‘lsin. Quyidagi amal PostgreSQL’dagi maktablar sonicha ish yaratishi mumkin.

~~~powershell
docker compose exec -T postgres psql -U demo -d demo -v ON_ERROR_STOP=1 -c "INSERT INTO analytics_pending (school_id) SELECT id FROM schools ON CONFLICT DO NOTHING"
docker compose exec -T postgres psql -U demo -d demo -c "SELECT count(*), min(queued_at) FROM analytics_pending"
Invoke-RestMethod http://localhost:8080/api/catalog/regions
~~~

Bu usul faqat qo‘shiladigan katalog uchun mos. PostgreSQL’dan o‘chirilgan maktabning eski nusxasi ClickHouse’da qolishi mumkin. Tahrirlash yoki o‘chirish qo‘shilganda versiya, o‘chirish belgisi va qayta qurish tartibini ham belgilang.

<a id="lokal"></a>
## 6. Lokal muhit, migratsiya va tiklash

### Yangi nusxa

Repo ildizida PowerShell orqali [ishga tushirish skripti](../../scripts/start.ps1) bilan ilovani ko‘taring. [Baza tavsifini](../../database/inspect.sql) to‘g‘ridan-to‘g‘ri PostgreSQL’dan o‘qib, bu hujjatdagi tuzilma bilan solishtiring.

~~~powershell
.\scripts\start.ps1
Get-Content -Raw database/inspect.sql | docker compose exec -T postgres psql -U demo -d demo -X -v ON_ERROR_STOP=1
~~~

Faqat sxemalarni qayta yaratib ko‘rish uchun yangi Compose loyiha nomi alohida volume’lar beradi. Bu misolda asosiy loyiha ham, uning ma’lumotlari ham saqlanadi.

~~~powershell
.\scripts\start.ps1 -InitOnly
$schemaProject = 'schema-' + [guid]::NewGuid().ToString('N')
docker compose -p $schemaProject up -d --wait postgres clickhouse
docker compose -p $schemaProject run --rm lab-init
Get-Content -Raw database/inspect.sql | docker compose -p $schemaProject exec -T postgres psql -U demo -d demo -X -v ON_ERROR_STOP=1
docker compose -p $schemaProject down
~~~

`down` volume’larni saqlaydi. Ularni qayta ishlatish uchun `$schemaProject` qiymatini saqlab qo‘ying. [Compose](../../docker-compose.yml) yangi PostgreSQL volume’da `database/migrations` fayllarini nom tartibida bajaradi. `lab-init` [mahalliy seed](../../database/seed/enterprise-lab.sql) orqali sinov mijozi, a’zolar va kvotani qo‘shadi. [Qo‘shimcha maktab](../../database/seed/demo.sql) alohida bajariladi.

| Tartib | SQL fayli | Natija |
|---|---|---|
| 1 | [001_init](../../database/migrations/001_init.sql) | `schools` va birinchi maktab |
| 2 | [002_outbox](../../database/migrations/002_outbox.sql) | Hodisalar va takrorlardan himoyalangan qabul |
| 3 | [003_catalog](../../database/migrations/003_catalog.sql) | `vector`, yordam yozuvlari, analitika navbati va katalog lentasi |
| 4 | [003_request_audit](../../database/migrations/003_request_audit.sql) | HTTP auditi va takroriy so‘rovlar |
| 5 | [004_notifications](../../database/migrations/004_notifications.sql) | Tashqi xabarlar navbati |
| 6 | [005_enterprise](../../database/migrations/005_enterprise.sql) | `enterprise` sxemasining 11 ta dastlabki jadvali |
| 7 | [006_enterprise_rls](../../database/migrations/006_enterprise_rls.sql) | Guruh rollari, ruxsatlar va RLS |
| 8 | [007_enterprise_module_limits](../../database/migrations/007_enterprise_module_limits.sql) | Fayl kvotasi, `document_history`, trigger va qo‘shimcha indekslar |
| 9 | [008_notification_delivery](../../database/migrations/008_notification_delivery.sql) | Xabar yetgan kanallar ro‘yxati |
| 10 | [009_search](../../database/migrations/009_search.sql) | `pg_trgm` va maktab qidiruvi indekslari |

Ikkita fayl `003` bilan boshlanadi. Migratsiyalar tarixini boshqa vositaga o‘tkazsangiz, ularni to‘liq fayl nomi bo‘yicha ajrating. ClickHouse [catalog.sql](../../database/clickhouse/catalog.sql) orqali mustaqil yaratiladi.

### Mavjud volume

Init skriptlari ilgari yaratilgan PostgreSQL volume’ni avtomatik yangilamaydi. Avval [zaxira](../../scripts/backup.sh) va [tiklash tartibi](../OPERATIONS-UZ.md) bilan tanishing. Sxemani `inspect.sql` orqali tekshiring va faqat yetishmayotgan migratsiyalarni tartib bilan bajaring. `006` uchun rollar yaratish, `007` uchun jadvallarni bloklash va barcha mijozlar ma’lumotini o‘qish huquqi zarur. `003_catalog` qayta bajarilsa mavjud maktablar yana analitika navbatiga tushadi.

Masalan, **007 gacha to‘liq yangilangan mahalliy nusxa** uchun PostgreSQL ishlab turgan holatda quyidagilarni bajaring.

~~~powershell
docker compose stop api worker
foreach ($file in '008_notification_delivery.sql', '009_search.sql') {
    docker compose exec -T postgres psql -U demo -d demo -X -v ON_ERROR_STOP=1 -f "/docker-entrypoint-initdb.d/$file"
    if ($LASTEXITCODE) { throw "Migratsiya to‘xtadi — $file" }
}
.\scripts\start.ps1
~~~

<a id="diagnostika"></a>
## 7. Diagnostika

~~~powershell
docker compose exec postgres psql -U demo -d demo
~~~

Quyidagi so‘rovlar ma’lumotni o‘zgartirmaydi.

~~~sql
SELECT count(*) AS schools FROM schools;
SELECT count(*) AS waiting, min(created_at) AS oldest FROM outbox WHERE sent_at IS NULL;
SELECT count(*) AS processed, max(processed_at) AS latest FROM processed_events;
SELECT count(*) AS waiting, min(queued_at) AS oldest FROM analytics_pending;
SELECT attempts, count(*) FROM notification_outbox WHERE sent_at IS NULL GROUP BY attempts;
SELECT status, count(*) FROM enterprise.job GROUP BY status;
SELECT extname, extversion FROM pg_extension WHERE extname IN ('vector', 'pg_trgm');
SELECT schemaname, tablename, policyname, roles FROM pg_policies WHERE schemaname = 'enterprise';
~~~

| Alomat | Birinchi tekshiruv |
|---|---|
| Maktab bor, xabar yo‘q | SQL seed bo‘lganini aniqlang. API yozuvi bo‘lsa `outbox.sent_at`, RabbitMQ, `.dead` va `processed_events` ni aynan hodisa ID si bo‘yicha solishtiring. |
| Hisobot bo‘sh yoki `503` | `analytics_pending`, `docker compose logs --tail 50 worker clickhouse` va API’dagi `Analytics__Url` ni tekshiring. |
| Tashqi xabarlar yig‘ilyapti | `Notifications__Enabled`, kanal sozlamalari va `attempts` ni tekshiring. Xabar yoqilmagan bo‘lsa yuborilmaydi. |
| Enterprise `403` yoki `409` | `sub`, `tenant_id`, faol a’zolik, rol, `reports.enabled`, hujjat versiyasi va kvota qatorini tegishli amalga qarab tekshiring. |
| Enterprise `503` | Runtime rolini, barcha 12 ta jadvalda RLS holatini va `007` ni tekshiring. Arxivda esa bucket, endpoint va yozish huquqini tekshiring. |
| Sekin so‘rov | [Diagnostika SQL](../../database/examples/performance.sql) orqali bloklovchi jarayonlar va indekslardan foydalanishni ko‘ring. |

<a id="kengaytirish"></a>
## 8. Boshqa loyihaga moslash

Masalan, mijozga tegishli `course` modulida `PRIMARY KEY (tenant_id, id)` yarating. `organization_id` mavjud bo‘lsa `FOREIGN KEY (tenant_id, organization_id) REFERENCES enterprise.organization(tenant_id, id)` bilan mijozlararo bog‘lanishni bazaning o‘zida cheklang. Yangi migratsiyada RLS, grantlar va so‘rovga mos indeksni birga yozing. [Qatlamlar](../architecture/repository-layout.md) bo‘yicha API, saqlash kodi va ikki mijozli izolyatsiya testini qo‘shing.

### Ixtiyoriy SQL misollari

Quyidagi obyektlar avtomatik migratsiyalar tarkibiga kirmaydi. [`demo_ref` modeli](../../database/examples/enterprise_schema.sql) normalizatsiya va alohida rollar tizimini ko‘rsatadi.

~~~mermaid
erDiagram
    region ||--o{ organization : region_id
    organization ||--o{ student : organization_id
    organization ||--o{ employee : organization_id
    person ||--o{ student : person_id
    person ||--o{ employee : person_id
    app_user ||--o{ user_role : user_id
    role ||--o{ user_role : role_id
    role ||--o{ role_permission : role_id
    permission ||--o{ role_permission : permission_id
    app_user o|--o{ audit_log : actor_id
    organization o|--o{ audit_log : organization_id
~~~

| `demo_ref` jadvali | Ustunlar va kalitlar |
|---|---|
| `region` | `id bigint identity PK`, `code text UQ`, `name text` |
| `organization` | `id bigint identity PK`, `region_id bigint FK`, `name text`, `created_at timestamptz = now()`. `ix_organization_region(region_id)` |
| `person` | `id uuid PK = gen_random_uuid()`, `full_name text` |
| `student` | `id bigint identity PK`, `person_id uuid FK`, `organization_id bigint FK`, `enrolled_at date = CURRENT_DATE`. UQ `(person_id, organization_id)`, `ix_student_org(organization_id)` |
| `employee` | `id bigint identity PK`, `person_id uuid FK`, `organization_id bigint FK`, `hired_at date`. UQ `(person_id, organization_id)`, `ix_employee_org(organization_id)` |
| `app_user` | `id uuid PK = gen_random_uuid()`, `issuer text`, `subject text`. UQ `(issuer, subject)` |
| `role` va `permission` | Har birida `id bigint identity PK`, `code text UQ` |
| `user_role` | `user_id uuid FK`, `role_id bigint FK`. PK `(user_id, role_id)` |
| `role_permission` | `role_id bigint FK`, `permission_id bigint FK`. PK `(role_id, permission_id)` |
| `audit_log` | `id bigint identity PK`, `actor_id uuid? FK`, `organization_id bigint? FK`, `action text`, `entity_type text`, `entity_id text`, `trace_id text?`, `created_at timestamptz = now()`. `ix_audit_org_date(organization_id, created_at DESC)`, `ix_audit_actor(actor_id, created_at DESC)` |

[Vaqt bo‘yicha bo‘lish](../../database/examples/partitioning.sql) misolida `demo_ref.event_history` ustunlari `id uuid = gen_random_uuid()`, `event_date date`, `payload jsonb`. PK `(event_date, id)`. `event_history_2026` va `event_history_2027` mos kalendar yilidagi satrlarni qabul qiladi. Boshqa sanalar uchun avval yangi bo‘lim kerak.

Qo‘lda qo‘shiladigan yana uchta obyekt — [`get_school_count()`](../../database/functions/get_school_count.sql) jami maktablarni `bigint` sifatida qaytaradi, [`schools_by_region`](../../database/views/schools_by_region.sql) hudud bo‘yicha `region text` va `school_count bigint` beradi, [`ix_schools_name`](../../database/indexes/ix_schools_name.sql) esa `schools(name)` indeksi. Oxirgisini qo‘shishdan oldin `ix_schools_order(name, id)` yetarliligini so‘rov rejasi orqali tekshiring.
