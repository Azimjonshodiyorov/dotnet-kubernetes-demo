# Timeout, retry, circuit breaker va bulkhead

[← Mundarija](../README.md)

## Nega kerak?
Tashqi servis nosozligi cascading failure bo'lishini oldini oladi.

## Vizual ishlash prinsipi
```mermaid
flowchart TD
 API --> Resilience --> ExternalAPI
```

## Qanday ishlaydi?
Latency budget total/attempt timeout; bounded retry+jitter; circuit breaker; concurrency isolation; fallback faqat semantik jihatdan to'g'ri. Non-idempotent POSTni ko'r-ko'rona retry qilmang.

## Yangi loyihada qanday qo'llanadi?
Named HttpClient va AddStandardResilienceHandler; unsafe retry disabled. Cancellation propagate. Broker retry va HTTP retry alohida policy.

## Qanday tekshiriladi?
WireMock orqali 503, slow response, open circuit, cancellation, recovery.

## Repositorydagi amaliy manba
[Manbani ochish](../../../src/Demo.Infrastructure/Http/ResilienceExtensions.cs). Bu fayl namuna yoki amaldagi kod bo'lishi mumkin; [holat jadvali](../STATUS.md) orqali farqlang.
