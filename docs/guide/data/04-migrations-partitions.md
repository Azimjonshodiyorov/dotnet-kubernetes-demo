# Migration, partitioning va reporting

[← Mundarija](../README.md)

## Nega kerak?
Schema evolyutsiyasi va katta data retentionni boshqaradi.

## Vizual ishlash prinsipi
```mermaid
flowchart TD
 Expand --> Backfill --> Switch --> Contract
```

## Qanday ishlaydi?
Backward compatible migration; lock timeout; backfill batch; index concurrently transaction blockdan tashqarida. Partition key query/retentionga mos; unique key partition ustunini o'z ichiga oladi. MV refresh ma'lumotni eskirtiradi.

## Yangi loyihada qanday qo'llanadi?
Production migration job, history va checksum; initdb faqat fresh volume. Partitionlarni oldindan yarating. MV CONCURRENTLY uchun populated view va mos unique index.

## Qanday tekshiriladi?
Old/new API schema compatibility, rollback/roll-forward, partition pruning va MV freshness.

## Repositorydagi amaliy manba
[Manbani ochish](../../../database/examples/partitioning.sql). Bu fayl namuna yoki amaldagi kod bo'lishi mumkin; [holat jadvali](../STATUS.md) orqali farqlang.
