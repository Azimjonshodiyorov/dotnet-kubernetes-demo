# MinIO, OpenSearch, Hangfire va SignalR

[← Mundarija](../README.md)

## Nega kerak?
Core APIga optional capabilities qo'shadi.

## Vizual ishlash prinsipi
```mermaid
flowchart TD
 API --> ObjectStorage
 API --> Search
 Worker --> Jobs
 API --> Realtime
```

## Qanday ishlaydi?
MinIO object key/metadata DB; presigned URL va upload size/type. Search index DBdan eventual consistent projection. Hangfire persistent jobs; SignalR reconnect va scale-out.

## Yangi loyihada qanday qo'llanadi?
[MinIO arxivi](07-object-storage.md) admin uchun ixtiyoriy. Enterprise hisobotlarini PostgreSQL navbati va Worker bajaradi. Katalog qidiruvi PostgreSQL’da. OpenSearch alohida laboratoriya, Hangfire va SignalR esa arxitektura variantlari.

## Qanday tekshiriladi?
Object access, orphan cleanup, reindex, duplicate job va reconnect test.

## Repositorydagi amaliy manba
[Manbani ochish](../../../docker/optional/compose.yaml). Bu fayl namuna yoki amaldagi kod bo'lishi mumkin; [holat jadvali](../STATUS.md) orqali farqlang.
