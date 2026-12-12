# PgBouncer, replication, Patroni va backup

[← Mundarija](../README.md)

## Nega kerak?
Availability va recovery; backup replicationning o'rnini bosmaydi.

## Vizual ishlash prinsipi
```mermaid
flowchart TD
 API --> PgBouncer --> Primary
 Primary --> Replica
 Primary --> Backup
```

## Qanday ishlaydi?
Pool budget = app replicas × max pool size + boshqa clients. Transaction pooling session state bilan cheklangan. Replica lag, failover fencing, DCS quorum. WAL archive PITR uchun.

## Yangi loyihada qanday qo'llanadi?
RPO/RTO belgilang; pgBackRest physical backup, pg_dump logical backup. Restore isolated muhitda test. HA topologiyasi universal docker compose emas.

## Qanday tekshiriladi?
Pool exhaustion load test, replica lag, restore drill va failover rehearsal.

## Repositorydagi amaliy manba
[Manbani ochish](../../../database/examples/pgbouncer/pgbouncer.ini). Bu fayl namuna yoki amaldagi kod bo'lishi mumkin; [holat jadvali](../STATUS.md) orqali farqlang.
