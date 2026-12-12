# PgBouncer va PostgreSQL monitoringi

Lokal [Compose](../../../docker-compose.yml) API hamda Worker’ni `pgbouncer` orqali `postgres` ga ulaydi. Transaction rejimida bir so‘rovdan keyingi so‘rov ayni DB sessiyasiga tushishi kafolatlanmaydi. Tenant konteksti tranzaksiya ichida `set_config(..., true)` orqali o‘rnatiladi. Migratsiya, backup, session lock va LISTEN uchun to‘g‘ridan-to‘g‘ri ulanish tanlang.

PgBouncer’da `SHOW POOLS` orqali `cl_waiting` va `sv_active` ni, PostgreSQL’da `pg_stat_activity` orqali uzoq transaksiya va locklarni kuzating. `DEFAULT_POOL_SIZE=20`, `MAX_CLIENT_CONN=200`, ilovalarning har bir asosiy Npgsql pool’i 15 gacha ulanish so‘raydi. Replica soni oshganda alohida Enterprise va Jobs pool’larini ham hisoblang.

Prometheus `postgres-exporter:9187` ni kuzatadi. [Monitoring](../../../observability/README.md) orqali `pg_up` ni ko‘ring. Eksporter PostgreSQL holatini beradi. PgBouncer statistikasi alohida admin konsolidan olinadi. Server uchun cheklangan monitoring loginini ajrating.
