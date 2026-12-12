# Enterprise backend — amaliy qo'llanma

```mermaid
flowchart TD
 Browser --> Routing
 Routing --> Correlation[Request ID]
 Correlation --> Exception[Exception handler]
 Exception --> Rate[Rate limiter]
 Rate --> Controller
 Controller --> Validator[FluentValidation]
 Validator --> UseCase[Application use case]
 UseCase --> Domain
 UseCase --> Port[Repository interface]
 Port --> Adapter[Persistence / Redis decorator]
 Adapter --> DB[(PostgreSQL)]
 UseCase --> Result
 Result --> Controller
 Controller --> Response[HTTP success envelope / ProblemDetails]
```

## Dependency rule
WebAPI transport va composition root; Application use case, port, Result va validator; Domain invariant; Infrastructure tashqi HTTP, Redis, Telegram; Persistence SQL. Domain hech qachon WebAPI yoki DBga reference qilmaydi. Application adapterga reference qilmaydi. Shared contract uchun, umumiy hamma narsani tashlash joyi emas.

## Result va response
Kutilgan xatolar Result.Failure(code,message). Noma'lum DB yoki runtime xatosi exception handlerga boradi. Success: {"success":true,"data":{},"traceId":"..."}. Error: RFC ProblemDetails, HTTP 400/429/500. Hamma javobni 200 qilish noto'g'ri. 401 authentication, 403 authorization, 404 missing, 409 conflict uchun keyingi featurelarda mapping yozing. Model binding xatosi MVC ProblemDetails orqali chiqadi.

## Validation
FluentValidation use-case chegarasida ishlaydi, Domain esa invariantni o'zi saqlaydi. DTO validator DB unique constraint o'rnini bosmaydi. Parallel requestlarda unique index kerak.

## Middleware
Javobdagi `X-Request-Id` so‘rovni loglardan topishga yordam beradi. Xato tafsilotlaridagi stack trace mijozga berilmaydi. Har bir API jarayoni [so‘rovlar limitini](../guide/backend/05-rate-limiting.md) foydalanuvchining `sub` qiymati, u bo‘lmasa ulanish IP manzili bo‘yicha hisoblaydi. Har bir kalitga bir daqiqada 120 ta so‘rov ajratiladi. Serverda health va metrics manzillariga kirishni ichki tarmoq bilan cheklang.

## Telegram
INotificationSender port va TelegramSender adapter mavjud. Token/ChatId real qiymati repositoryga yozilmaydi. Adapter hozir avtomatik chaqirilmaydi. Yangi featureda DI orqali HttpClient BaseAddress https://api.telegram.org/ va secret config bilan register qiling. Telegram token URL pathda bo'lgani uchun HTTP request URL loggingni o'chiring yoki redakt qiling; HttpClient telemetryda ham token chiqmasin. Xabarni background queue orqali yuboring, requestni Telegramga bog'lab qo'ymang. Retry POST duplicate notification yaratishi mumkin; notification outbox va dedup strategiyasi kerak. Faqat ruxsat berilgan chatga test yuboring.

## Resilience
ResilienceExtensions named HttpClient uchun standard pipeline beradi. Retry unsafe methodsda o'chirilgan. Bu opt-in extension, demo API tashqi GET endpoint ishlatmagani sabab avtomatik trafik yo'q. Timeout, retry va circuit breaker latency budgetga moslanadi. Fallback faqat biznesga mos bo'lsa ishlatiladi.

## Yangi feature
1. Domain entity/invariant.
2. Application command/query, validator, port, Result.
3. Persistence migration, parameterized SQL, transaction.
4. Infrastructure cache/notification optional adapter.
5. WebAPI controller, auth policy va response.
6. Unit, integration, contract, load tests.
7. ADR, metrics, runbook, deployment review.
