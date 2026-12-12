# Middleware, filter va exception handling

[← Mundarija](../README.md)

## Nega kerak?
Har requestda takrorlanadigan vazifalarni markazlashtiradi.

## Vizual ishlash prinsipi
```mermaid
flowchart TD
 Request --> Correlation --> Exception --> Routing --> Auth --> Rate --> Controller
```

## Qanday ishlaydi?
Middleware umumiy pipeline; MVC filter faqat MVC action; endpoint filter minimal API uchun. Correlation ID, exception handling, structured logs, forwarded headers, CORS, auth, limiter orderini ongli tanlang.

## Yangi loyihada qanday qo'llanadi?
Trace ID log va responsega; production 500 stack trace bermasin. Request body/token loglamang. Trusted proxy bo'lmasa X-Forwarded-For ga ishonmang.

## Qanday tekshiriladi?
Exception test, canceled request, invalid proxy header va 429 test.

## Repositorydagi amaliy manba
[Manbani ochish](../../../src/Demo.WebAPI/Middlewares/ExceptionHandler.cs). Bu fayl namuna yoki amaldagi kod bo'lishi mumkin; [holat jadvali](../STATUS.md) orqali farqlang.
