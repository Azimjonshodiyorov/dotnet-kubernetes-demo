# RabbitMQ, Outbox, Inbox va DLQ

[← Mundarija](../README.md)

## Nega kerak?
DB commit va asinxron delivery orasidagi yo'qotish xavfini kamaytiradi.

## Vizual ishlash prinsipi
![Outbox flow](../../images/outbox.svg)

```mermaid
sequenceDiagram
  participant A as API
  participant DB as PostgreSQL
  participant W as Worker
  participant B as RabbitMQ
  A->>DB: BEGIN / INSERT school / INSERT outbox
  A->>DB: COMMIT
  W->>DB: SELECT FOR UPDATE SKIP LOCKED
  W->>B: Publish persistent message
  B-->>W: Publisher confirm
  W->>DB: Mark sent / COMMIT
  B->>W: Deliver
  W->>DB: INSERT processed_events ON CONFLICT DO NOTHING
  W->>B: ACK after DB commit
```

## Qanday ishlaydi?
Transactional outbox atomar DB write; publisher confirm; consumer ACK commitdan keyin; unique event ID dedup. At-least-once duplicate mumkin. Ordering per aggregate kerak bo'lsa partition/sequence.

## Yangi loyihada qanday qo'llanadi?
Durable queue, persistent messages, prefetch, retry with backoff, poison event DLQ. Publisher va consumer alohida workload bo'lsa KEDA consumerga ishlaydi. Demo ikkalasini bitta workerda bajaradi.

## Qanday tekshiriladi?
Anonim lokal Compose muhitida quyidagi misol yangi maktab yaratadi. Worker hodisani qayta ishlagach, `outbox` va `processed_events` yozuvlarini solishtiring.

~~~bash
curl -X POST http://localhost:8080/api/schools \
  -H 'Content-Type: application/json' \
  -d '{"name":"Demo school","region":"Tashkent"}'
curl http://localhost:8080/api/schools
docker compose exec postgres psql -U demo -d demo -c "SELECT * FROM outbox;"
docker compose exec postgres psql -U demo -d demo -c "SELECT * FROM processed_events;"
~~~

Broker uzilishi, ACK oldidan Worker to‘xtashi va bir hodisaning ikki marta yetib kelishini alohida sinang.

## Repositorydagi amaliy manba
[Manbani ochish](../../../src/Demo.Worker/Program.cs). Bu fayl namuna yoki amaldagi kod bo'lishi mumkin; [holat jadvali](../STATUS.md) orqali farqlang.
