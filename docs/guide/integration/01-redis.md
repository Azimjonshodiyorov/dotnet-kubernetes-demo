# Redis cache va consistency

[← Mundarija](../README.md)

## Nega kerak?
Takroriy readlarni DBdan olib tashlaydi.

## Vizual ishlash prinsipi
```mermaid
sequenceDiagram
  participant U as Angular
  participant N as NGINX
  participant A as .NET API
  participant C as Redis
  participant P as PostgreSQL
  U->>N: GET /api/schools
  N->>A: Forward request
  A->>C: Get schools
  alt Cache hit
    C-->>A: Cached JSON
  else Cache miss
    A->>P: SELECT schools
    P-->>A: Rows
    A->>C: SET TTL 30s
  end
  A-->>N: HTTP 200
  N-->>U: JSON
```

## Qanday ishlaydi?
Bu oqim `GET /api/schools` uchun. Redis javob bermasa, API ro‘yxatni PostgreSQL’dan oladi. Yozuv saqlangach, kesh tozalanadi. Parallel o‘qish eski ro‘yxatni qayta keshlashi mumkin. Sahifali `GET /api/v1/schools` bevosita bazaga murojaat qiladi.

## Yangi loyihada qanday qo'llanadi?
Key prefix tenant/version bilan; TTL jitter; null caching qisqa; distributed lock faqat zarur bo'lsa. Redis failureda DB fallback va concurrency budget. Secret/TLS productionda.

## Qanday tekshiriladi?
Hit/miss, Redis down, stale cache, parallel write va key isolation test.

## Repositorydagi amaliy manba
[Redis dekoratori](../../../src/Demo.Infrastructure/Features/Schools/CachedSchools.cs) · [V1 yozuvidan so‘ng keshni tozalash](../../../src/Demo.Infrastructure/Features/Schools/CacheInvalidatingSchoolCreator.cs)
