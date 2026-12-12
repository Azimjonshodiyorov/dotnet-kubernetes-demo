# Testing pyramid va performance

[← Mundarija](../README.md)

## Nega kerak?
Regression va production riskni kamaytiradi.

## Vizual ishlash prinsipi
```mermaid
flowchart TD
 Unit --> Integration --> Contract --> E2E --> Load
```

## Qanday ishlaydi?
xUnit pure rules; Testcontainers real DB/broker; WireMock external HTTP; architecture tests dependencies; Playwright browser; k6 load; Respawn reset. Test data synthetic.

## Yangi loyihada qanday qo'llanadi?
CI build/test + Compose smoke; integration DB env. Load test baseline, warmup, ramp, p95/p99 va error rate. Do not load test production without approval.

## Qanday tekshiriladi?
Valid/invalid flow, timeout, duplicate, auth negative, migration compatibility.

## Repositorydagi amaliy manba
[Manbani ochish](../../../tests/Demo.UnitTests/ResultTests.cs). Bu fayl namuna yoki amaldagi kod bo'lishi mumkin; [holat jadvali](../STATUS.md) orqali farqlang.
