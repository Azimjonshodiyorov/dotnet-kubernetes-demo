# System design va loyiha chegaralari

[← Mundarija](../README.md)

## Nega kerak?
Talablar aniqlanmasdan texnologiya tanlash ortiqcha murakkablik keltiradi.

## Vizual ishlash prinsipi
```mermaid
flowchart TD
 Client --> API --> Domain --> DB
```

## Qanday ishlaydi?
Actors, use cases, data classification, throughput, latency, SLO, RPO/RTO yozing. Modular monolithdan boshlang; mustaqil deploy yoki scale zarur bo'lgandagina servis ajrating.

## Yangi loyihada qanday qo'llanadi?
ADR, context diagram, container diagram, ERD va API contract tayyorlang. Har bir dependency uchun owner belgilang.

## Qanday tekshiriladi?
Bir feature uchun architecture review: failure path, access control, data consistency, migration va rollback.

## Repositorydagi amaliy manba
[Manbani ochish](../../../docs/adr/000-template.md). Bu fayl namuna yoki amaldagi kod bo'lishi mumkin; [holat jadvali](../STATUS.md) orqali farqlang.
