# Belgidan sababgacha

Avval vaqt, endpoint, HTTP status, `X-Request-Id` va oxirgi o‘zgarishni yozib oling. [Monitoring](../observability/README.md) yordamida ayni vaqt oralig‘ini ko‘ring.

| Belgi | Qayerdan tekshirish | Tuzatish yoki keyingi qadam |
|---|---|---|
| SDK topilmadi | `dotnet --list-sdks`, [global.json](../global.json) | .NET 10 SDK va NuGet manbasini tekshiring |
| Angular yig‘ilmaydi | `node -v` va frontend katalogidagi `npm ci` | Node 22.12+ yoki 24.x. Lock faylini saqlang |
| Docker named pipe yoki TLS xatosi | `docker info`, `docker context show`, Docker Desktop logi | Linux Engine va foydalanuvchi ruxsatini tekshiring. Registry timeout bo‘lsa DNS, proxy va tarmoqni tekshiring. [Docker’siz tekshiruv](guide/operations/05-test-labs.md) |
| Compose qiymat so‘rayapti | `docker compose config -q` | `.env.example` va `.env` kalitlarini solishtiring. Eski volume parolini almashtirmang |
| Angular ochilib, forma chiqmaydi | `/api/auth/config` va browser Network | Proxy, API, OIDC discovery, redirect URI va origin mosligini tekshiring |
| 401 / 403 | JWT issuer, audience, roles, tenant va a’zolik | 401 da sessiyani yangilang. 403 da `schools.read`, `schools.write` yoki `enterprise.member` ni tekshiring |
| 409 | `Idempotency-Key`, document version va quota | Bir amal uchun bir xil body va kalit yuboring. Holat o‘zgargan bo‘lsa qayta o‘qing |
| 429 | `Retry-After` | Ko‘rsatilgan vaqtni kuting. Limit jarayon ichida, anonim proxy klientlari bitta IP bo‘lishi mumkin |
| 503 readiness | `docker compose logs --tail 50 api postgres pgbouncer` | Avval ulanish va `schools` jadvali. Keyin [sxema inventari](../database/inspect.sql) va migratsiyalar |
| Hisobot bo‘sh | `analytics_pending` va `docker compose logs worker clickhouse` | API va Worker’da `Analytics__Url`, foydalanuvchi, parol hamda `school_catalog` jadvali |
| Yozuv eskirgan | V1 ro‘yxatni eski `/api/schools` bilan solishtiring | Redis prefiksi, invalidatsiya, 30 soniyalik TTL. Boshqa loyiha bilan bir xil kalit ishlatmang |
| Fayl arxivlanmaydi | `storageEnabled`, admin roli, bucket va endpoint | 1 MiB limit, S3 huquqi, TLS, MinIO bucket-init logini tekshiring |
| Pod ishga tushmaydi | `kubectl -n demo describe pod POD` | Image, ikkita Secret, environment, securityContext, readiness sababini [deployment](deployment.md) bilan solishtiring |

## Yozuv bor, hodisa ko‘rinmaydi

~~~sql
SELECT count(*) AS waiting, min(created_at) AS oldest FROM outbox WHERE sent_at IS NULL;
SELECT o.id, o.sent_at, p.processed_at
FROM outbox o LEFT JOIN processed_events p ON p.id = o.id
ORDER BY o.created_at DESC LIMIT 20;
SELECT count(*), min(queued_at) FROM analytics_pending;
SELECT attempts, count(*) FROM notification_outbox WHERE sent_at IS NULL GROUP BY attempts;
~~~

`sent_at` bo‘sh bo‘lsa Worker va RabbitMQ ulanishini, to‘ldirilgan va `processed_at` bo‘sh bo‘lsa consumer va `.dead` navbatini tekshiring. Tashqi xabar yuborish o‘chiq bo‘lsa `notification_outbox` yig‘ilishi kutiladi. `attempts=5` uchun provayder xatosini aniqlang. Bir xil ID ni qayta ishlashdan avval yetkazilgan kanallarni ko‘ring.

[PostgreSQL runbook](runbooks/postgres.md) · [API runbook](runbooks/api-errors.md) · [PITR](OPERATIONS-UZ.md)
