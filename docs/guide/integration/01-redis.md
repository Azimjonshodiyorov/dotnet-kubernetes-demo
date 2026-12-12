# Redis cache va consistency

[← Mundarija](../README.md)

## Nega kerak?
Takroriy readlarni DBdan olib tashlaydi.

## Vizual ishlash prinsipi
```mermaid
flowchart TD
 API --> Cache
 Cache --> DB
```

## Qanday ishlaydi?
Cache-aside: miss DB, TTL bilan set, write commitdan keyin invalidate. Stale read race, stampede, eviction. Cache source of truth emas.

## Yangi loyihada qanday qo'llanadi?
Key prefix tenant/version bilan; TTL jitter; null caching qisqa; distributed lock faqat zarur bo'lsa. Redis failureda DB fallback va concurrency budget. Secret/TLS productionda.

## Qanday tekshiriladi?
Hit/miss, Redis down, stale cache, parallel write va key isolation test.

## Repositorydagi amaliy manba
[Redis dekoratori](../../../src/Demo.Infrastructure/Features/Schools/CachedSchools.cs) · [V1 yozuvidan so‘ng keshni tozalash](../../../src/Demo.Infrastructure/Features/Schools/CacheInvalidatingSchoolCreator.cs)
