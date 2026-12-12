# Telegram notification va alert routing

[← Mundarija](../README.md)

## Nega kerak?
Operatorga muhim hodisalarni xavfsiz yetkazadi.

## Vizual ishlash prinsipi
```mermaid
flowchart TD
 UseCase --> NotificationOutbox --> Worker --> Telegram
```

## Qanday ishlaydi?
Application port, Infrastructure adapter, background dispatch. Bot token secret, URL logging redaction; chat ID ruxsatli bo'lsin. PII va stack trace yubormang.

## Yangi loyihada qanday qo'llanadi?
BotFather tokenini secret storega kiriting; HttpClient BaseAddress; SendMessage POST timeout; 429 retry-after; duplicate notification ehtimolini hisobga oling. Demo adapter avtomatik dispatch qilmaydi.

## Qanday tekshiriladi?
Fake HTTP handler bilan success, 429, timeout va token redaction; real test faqat ruxsatli chat.

## Repositorydagi amaliy manba
[Manbani ochish](../../../src/Demo.Infrastructure/Notifications/TelegramSender.cs). Bu fayl namuna yoki amaldagi kod bo'lishi mumkin; [holat jadvali](../STATUS.md) orqali farqlang.
