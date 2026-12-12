# Rate limiting, quota va concurrency

[← Mundarija](../README.md)

## Nega kerak?
Abuse va overload vaqtida resurslarni himoya qiladi.

## Vizual ishlash prinsipi
```mermaid
flowchart TD
 Client --> Gateway --> Limiter --> API
```

## Qanday ishlaydi?
Fixed window sodda, sliding window yumshoqroq, token bucket burst, concurrency limiter inflight so'rovni cheklaydi. 429 va Retry-After. Pod-local limit global emas.

## Yangi loyihada qanday qo'llanadi?
Hozirgi demo 120/min/IP per process. Production gateway yoki Redis distributed algorithm; authenticated user/tenant key. Trusted proxy va NATni hisobga oling. Health endpointni alohida ichki policyga ajrating.

## Qanday tekshiriladi?
Limit chegarasi, burst, ikki pod, NAT va retry-after test.

## Repositorydagi amaliy manba
[Manbani ochish](../../../src/Demo.WebAPI/Program.cs). Bu fayl namuna yoki amaldagi kod bo'lishi mumkin; [holat jadvali](../STATUS.md) orqali farqlang.
