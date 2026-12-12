# PostgreSQL Enterprise Architecture

## 1. Amaldagi demo ERD
```mermaid
erDiagram
 SCHOOLS {
  uuid id PK
  text name
  text region
 }
 OUTBOX {
  uuid id PK
  jsonb payload
  timestamptz created_at
  timestamptz sent_at
  integer attempts
 }
 PROCESSED_EVENTS {
  uuid id PK
  jsonb payload
  timestamptz processed_at
 }
 SCHOOLS ||..o{ OUTBOX : "logical event payload"
 OUTBOX ||..o| PROCESSED_EVENTS : "logical event id"
```
Bu bog'lanishlar logical: outbox payload va processed event orasida FK yo'q. Eventlar mustaqil retention bilan saqlanadi. Amaldagi schools.region text; quyidagi normalized model yangi loyiha uchun alohida laboratoriya, mavjud APIga avtomatik ulanmaydi.

## 2. Tavsiya etilgan normalized ERP model
```mermaid
erDiagram
 REGION ||--o{ ORGANIZATION : contains
 ORGANIZATION ||--o{ STUDENT : enrolls
 PERSON ||--o{ STUDENT : identity
 ORGANIZATION ||--o{ EMPLOYEE : employs
 PERSON ||--o{ EMPLOYEE : identity
 APP_USER ||--o{ USER_ROLE : assigned
 ROLE ||--o{ USER_ROLE : maps
 ROLE ||--o{ ROLE_PERMISSION : grants
 PERMISSION ||--o{ ROLE_PERMISSION : maps
 APP_USER ||--o{ AUDIT_LOG : performs
 ORGANIZATION ||--o{ AUDIT_LOG : scopes
```
[SQL modeli](../../database/examples/enterprise_schema.sql). Alohida demo_ref schema: core API schema bilan aralashmaydi.

## 3. Schema chegaralari
- ref: region, status va boshqa reference data.
- core: person, organization va biznes entity.
- auth: user, role, permission, mapping; token/passwordni custom plaintext saqlamang, IdP ishlating.
- audit: actor, action, timestamp va object reference; sensitive payloadni cheklang.
- integration: outbox, inbox, delivery state.
- reporting: views, materialized views, agregatlar.
Namuna SQL bitta demo_ref schema ishlatadi; real loyihada ownership, grants va schema chegaralarini alohida rejalashtiring.

## 4. HA va read/write routing
```mermaid
flowchart TD
 API --> Pool[PgBouncer transaction pool]
 Pool --> Primary[(Primary read/write)]
 Primary -->|WAL streaming| Replica1[(Replica 1)]
 Primary -->|WAL streaming| Replica2[(Replica 2)]
 Primary --> Backup[pgBackRest / WAL archive]
 Patroni -. failover .-> Primary
 DCS[etcd quorum] -. coordination .-> Patroni
 ReadAPI[Read-only query client] --> Replica1
 ReadAPI --> Replica2
```
Production topology misoli, avtomatik HA o'rnatilmagan. Patroni leader election, fencing va DCS quorum talab qiladi. Read replica lag sabab write-after-read primaryga borishi kerak. PgBouncer transaction mode session state, temp table, LISTEN va prepared statement compatibility talablarini tekshirish kerak. Npgsql pooling bilan umumiy connection budgetni hisoblang. Lokal PgBouncer namunasi alohida config sifatida berilgan.

## 5. Index va query tuning
```sql
EXPLAIN (ANALYZE, BUFFERS) SELECT * FROM schools WHERE region='Tashkent';
SELECT pid, wait_event_type, wait_event, now()-query_start AS duration
FROM pg_stat_activity WHERE state='active' AND pid<>pg_backend_pid();
SELECT pid, pg_blocking_pids(pid) AS blockers FROM pg_stat_activity
WHERE cardinality(pg_blocking_pids(pid))>0;
```
ANALYZE queryni haqiqatan bajaradi, write queryda ehtiyot bo'ling. B-tree equality/range; GIN jsonb/fulltext; BRIN fizik tartibli katta table. Composite index ustun tartibini WHERE/ORDER BY bilan moslang. Index write va disk xarajati keltiradi. pg_stat_statements shared_preload_libraries va restart talab qilishi mumkin. [SQL lab](../../database/examples/performance.sql).

## 6. Partition, materialized view, migration
Partition faqat pruning, retention yoki maintenance foydasi bo'lsa tanlanadi. PK/unique partition keyni ham o'z ichiga olishi kerak. MV refresh eskirgan ma'lumotni keltiradi; CONCURRENTLY uchun mos unique index va populated view kerak. Migration: expand → backfill → switch → contract. DDL lock timeout, backup va rollback/roll-forward plan tayyorlang. Compose init script migration runner emas.

## 7. Backup va monitoring
pg_dump logical backup; pgBackRest physical/WAL PITR. Restore test qilinmagan backupga ishonmang. RPO/RTO belgilang. PostgreSQL exporter uchun minimal monitoring role, TLS va credential kerak. Track: connections, replication lag, deadlocks, transaction age, disk/WAL, cache hit, slow queries. CDC/Debezium optional: logical replication slots WAL diskini to'ldirishi mumkin; retention va lag monitoring shart. pgTAP alohida test DBda.
