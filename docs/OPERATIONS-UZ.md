# Katalogni ishga tushirish va tiklash

## Eski PostgreSQL 16 bazasini yangilash

Yangi volume uchun migratsiyalar avtomatik ishlaydi. Eski bazada [sxema inventari](../database/inspect.sql) orqali mavjud obyektlarni [migratsiyalar ro‘yxati](database/ARCHITECTURE-UZ.md) bilan solishtiring. Zaxiradan tiklashni sinang. Mavjud .env ga [.env.example](../.env.example) dagi yetishmagan kalitlarni kiriting. Avvalgi PostgreSQL va RabbitMQ parollarini saqlang. Quyidagi misol faqat 001 va 002 qo‘llangan lokal baza uchun.

~~~powershell
docker compose stop api worker
docker compose up -d --wait postgres
$pending = Get-ChildItem database/migrations/*.sql | Where-Object Name -ge '003_' | Sort-Object Name
foreach ($file in $pending) {
    docker compose exec -T postgres psql -U demo -d demo -v ON_ERROR_STOP=1 -f "/docker-entrypoint-initdb.d/$($file.Name)"
    if ($LASTEXITCODE) { throw $file.Name }
}
docker compose up --build -d
~~~

Har bir faylni alohida nazorat qiling. Oldin bajarilgan migratsiyalarni ro‘yxatdan chiqaring. Ikkala 003 fayli ham kerak. 003_catalog mavjud maktablarni analytics_pending ga qo‘yadi. 007 kvotalarni qayta hisoblaydi, 008 xabar yetkazilgan kanallarni saqlaydi, 009 qidiruv indekslarini quradi. Katta bazada vaqt va disk sarfini stagingda o‘lchang. Yangilashda down -v ishlatmang.

## Tizimni tekshirish

1. Angular’da maktab qo‘shing. API va Worker PgBouncer orqali PostgreSQL bilan ishlaydi. Transaction pooling sabab session SET, LISTEN va session lock uchun alohida to‘g‘ridan-to‘g‘ri ulanish ishlating.
2. Xabarlar paneli RabbitMQ orqali kelgan processed_events yozuvlarining oxirgi 10 tasini ko‘rsatadi. Bu umumiy katalog lentasi. Shaxsiy xabarlar uchun tenant va qabul qiluvchi filtri kerak.
3. AnalyticsWorker 500 tagacha yozuvni ClickHouse ga jo‘natadi. Muvaffaqiyatli javobdan keyin navbatni tozalaydi. Bir xil ID takrori FINAL bilan bir marta hisoblanadi. Hisobot 100 ta eng yirik hududni qaytaradi. Hozir faqat yangi maktab qo‘shish qo‘llanadi. Update/delete joriy etilsa versiya va o‘chirish hodisasini ham kiriting.
4. Yordam panelida maktab deb yozing. Qidiruv text va ixtiyoriy tag bilan yoki 768 elementli embedding bilan ishlaydi. Importda bo‘sh vektor SQL NULL bo‘lsin. Savol va qidiruv vektorlarini bir xil model bilan yarating. Model avtomatik ishga tushmaydi.
5. MCP klientida Streamable HTTP manzili http://localhost:8080/mcp. catalog_help vositasiga text parametrini bering. U faqat yordam yozuvlarini o‘qiydi. Lokal rejimdan tashqarida access token kerak.
6. Prometheus da up{job="collector"} va up{job="demo-api"} qiymati 1 bo‘lishi kerak. [Monitoring](../observability/README.md) orqali alertlarni tekshiring. Tashqi xabar uchun Alertmanager receiver sozlang.

~~~powershell
Invoke-RestMethod http://localhost:8080/api/catalog/regions
Invoke-RestMethod http://localhost:8080/api/catalog/notifications
Invoke-RestMethod http://localhost:8080/api/catalog/search -Method Post -ContentType application/json -Body '{"text":"maktab","tag":"catalog"}'
docker compose exec -T postgres psql -U demo -c "SELECT count(*), min(queued_at) FROM analytics_pending"
~~~

## PITR

WAL arxivi avtomatik ishlaydi. Base backupni alohida oling. Zaxira ID sini saqlang. Tiklash nuqtasi zaxira tugaganidan keyin, xato tranzaksiyasi commitidan oldin bo‘lsin. Skript UTC vaqtini qabul qiladi. Maqsaddan keyingi commit ham arxivga tushishi kerak.

~~~powershell
docker compose exec -T -u postgres postgres sh /scripts/pitr.sh backup
docker compose exec -T postgres psql -U demo -c "SHOW archive_mode; SHOW archive_command; SELECT pg_switch_wal();"
docker compose exec -T postgres psql -U demo -c "SELECT archived_count, failed_count, last_archived_wal FROM pg_stat_archiver"
# ID va vaqtni o‘zingizdagi qiymatga almashtiring
docker compose exec -T -u postgres postgres sh /scripts/pitr.sh restore backup.ABC12345 2026-12-12T10:30:00Z
~~~

Skript zaxirani pg_verifybackup bilan tekshiradi, yangi katalogda recovery.signal yaratadi, WAL replay tugashini kutadi, maktablar sonini ko‘rsatadi va nusxani to‘xtatadi. Asosiy bazaga yozmaydi. Tiklangan katalog archive volume ichida qoladi. WAL va backup avtomatik o‘chmaydi. Diskni kuzating. Lokal volume bitta hostdagi avariyadan himoya qilmaydi. Production uchun alohida saqlash joyi, shifrlash, retention, jadval va tiklash sinovi kerak. Haqiqiy failoverdan keyin Redis va ClickHouse holatini qayta moslang.

[PostgreSQL PITR](https://www.postgresql.org/docs/16/continuous-archiving.html) · [pgvector](https://github.com/pgvector/pgvector) · [PgBouncer](https://www.pgbouncer.org/features.html) · [MCP C#](https://csharp.sdk.modelcontextprotocol.io/) · [Collector](https://opentelemetry.io/docs/collector/internal-telemetry/)
