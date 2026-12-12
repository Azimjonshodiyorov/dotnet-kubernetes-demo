# Monitoring va nosozlikni aniqlash

~~~mermaid
flowchart LR
  API[demo-api] -->|OTLP| C[Collector]
  W[demo-worker] -->|OTLP| C
  C -->|logs| L[Loki]
  C -->|traces| T[Tempo]
  P[Prometheus] -->|scrape| API
  P -->|scrape| C
  P --> PG[PostgreSQL exporter]
  P --> R[Redis exporter]
  P --> MQ[RabbitMQ metrics]
  P --> AM[Alertmanager]
  G[Grafana] --> P
  G --> T
  G --> L
~~~

[Compose](../docker-compose.yml) va [Collector](opentelemetry/collector.yml) OTLP gRPC’ni 4317-portda qabul qiladi. API va Worker uchun `OTEL_EXPORTER_OTLP_ENDPOINT=http://collector:4317` beriladi. Ushbu yo‘l ilovaning OpenTelemetry loglarini uzatadi. Boshqa konteynerlarning stdout loglarini `docker compose logs` orqali ko‘ring.

1. [Targets](http://localhost:9090/targets) sahifasida `demo-api`, `collector`, `postgres`, `redis` va `rabbitmq` uchun oxirgi scrape’ni ko‘ring. `up=1` exporter javob berganini bildiradi. DB va keshga ulanish uchun `pg_up` va `redis_up` ni ham tekshiring.
2. [Grafana](http://localhost:3000) ga `admin` va `.env` dagi `GRAFANA_PASSWORD` bilan kiring. **Demo API RED metrics** dashboardida trafik, 5xx xatolar, p95 va servislar holati bor.
3. API javobidan `X-Request-Id` ni oling. Explore → Tempo’da trace ID bo‘yicha qidiring. Explore → Loki’da `{service_name="demo-api"}` yoki `{service_name="demo-worker"}` bilan vaqt oralig‘ini toraytiring. Trace barcha xabarlarda matn sifatida chiqmasligi mumkin. Worker publish va consume izlarini `messaging.message.id` orqali solishtiring. HTTP va asinxron navbat turli trace bo‘lishi mumkin.
4. [Prometheus alerts](http://localhost:9090/alerts) va [Alertmanager](http://localhost:9093) orqali firing holatini ko‘ring. Lokal `local` receiver tashqariga xabar jo‘natmaydi. Haqiqiy kanal uchun [routing](prometheus/alertmanager.yml) va secretlarni muhitda sozlang.

| Muammo | PromQL | Birinchi tekshiruv |
|---|---|---|
| API ishlamayapti | `up{job="demo-api"}` | API logi va `/health/ready` |
| Kechikish | `histogram_quantile(0.95, sum by (le) (rate(http_request_duration_seconds_bucket[5m])))` | Endpoint trace, DB lock va pool |
| Server xatosi | `sum(rate(http_requests_received_total{code=~"5.."}[5m]))` | Vaqt oralig‘i va trace ID |
| Redis yoki PostgreSQL uzilgan | `redis_up == 0 or pg_up == 0` | Exporter loginlari, DNS, ulanish limiti |
| Worker ortda qolyapti | `sum(rabbitmq_queue_messages_ready)` | Consumer soni, outbox, xato navbati |
| Trace yo‘qolyapti | `sum(increase(otelcol_exporter_send_failed_spans[5m]))` | Collector va Tempo loglari |

[Servis qoidalari](prometheus/rules.yml) 2 daqiqa mavjud bo‘lmagan target, 5 daqiqa davomida 5% dan yuqori 5xx yoki 100 dan ortiq navbatni kuzatadi. [Trace qoidalari](prometheus/alerts.yml) Collector uzilishi, yo‘qotish va eksport navbatini kuzatadi. Bu lokal boshlang‘ich chegaralar. Yangi servisda real trafik va SLO asosida moslang.

Yangi muhitga [datasource](grafana/datasources.yml), [dashboard](grafana/dashboards/api.json), [scrape](prometheus/prometheus.yml), [Loki](loki/loki.yml) va [Tempo](tempo/tempo.yml) fayllarini birga moslang. Monitoring portlarini ichki tarmoqda saqlang. Doimiy disk, saqlash muddati, kirish ruxsatlari va tashqi ogohlantirishlar lokal namunadan alohida sozlanadi.
