# Index, EXPLAIN va query optimization

[← Mundarija](../README.md)

## Nega kerak?
CPU, disk I/O va latency xarajatini kamaytiradi.

## Vizual ishlash prinsipi
```mermaid
flowchart TD
 SQL --> Planner --> Scan --> Result
```

## Qanday ishlaydi?
B-tree equality/range/order; GIN jsonb/FTS; BRIN katta fizik tartibli data. Composite index leftmost prefix, partial index predicate, INCLUDE covering. Index write overhead keltiradi.

## Yangi loyihada qanday qo'llanadi?
EXPLAIN (ANALYZE, BUFFERS) read queryda actual rows/loops, estimates, sort spill va buffer readni ko'ring. pg_stat_statements orqali total time va calls; statistikani ANALYZE.

## Qanday tekshiriladi?
Old/new query plan va p95 latency taqqoslang; real data distribution, parameter values.

## Repositorydagi amaliy manba
[Manbani ochish](../../../database/examples/performance.sql). Bu fayl namuna yoki amaldagi kod bo'lishi mumkin; [holat jadvali](../STATUS.md) orqali farqlang.
