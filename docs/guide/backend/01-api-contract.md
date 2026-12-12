# API response, HTTP status va pagination

[← Mundarija](../README.md)

## Nega kerak?
Client xatoni bir xil formatda tushunadi; katta listlar nazoratlanadi.

## Vizual ishlash prinsipi
```mermaid
flowchart TD
 Client --> Controller --> Result --> HTTP
```

## Qanday ishlaydi?
Success envelope data/traceId; xato ProblemDetails. 201 create, 204 no content, 400 validation, 401 no identity, 403 forbidden, 404 missing, 409 conflict, 429 quota. Page size chegarasi, deterministic ORDER BY; katta listlar uchun keyset.

## Yangi loyihada qanday qo'llanadi?
GET /api/schools?limit=50&after=cursor kabi contract; cursor opaque bo'lsin. Versioning uchun /api/v1; breaking change yangi version. Hozirgi endpoint pagination qilmaydi.

## Qanday tekshiriladi?
Invalid body, missing entity, duplicate, rate limit va response schema contract testlari.

## Repositorydagi amaliy manba
[Manbani ochish](../../../src/Demo.WebAPI/Contracts/ApiResponse.cs). Bu fayl namuna yoki amaldagi kod bo'lishi mumkin; [holat jadvali](../STATUS.md) orqali farqlang.
