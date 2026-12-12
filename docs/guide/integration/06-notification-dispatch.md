# Telegram va SMTP

`RabbitMQ → processed_events → notification_outbox → NotificationWorker → Telegram / SMTP`

[Worker](../../../src/Demo.Worker/Services/NotificationRegistration.cs) uchun `Notifications__Enabled=true` va kamida bitta kanal kerak. Compose’da kalitlarni Worker’ning `environment` bo‘limiga yoki alohida overlay’ga uzating. Faqat `.env` ga yozish ularni konteynerga avtomatik uzatmaydi.

| Kanal | Kalitlar |
|---|---|
| Telegram | `Telegram__Token`, `Telegram__ChatId` |
| SMTP | `Smtp__Host`, `Smtp__Port` (587), `Smtp__Username`, `Smtp__Password`, `Smtp__Recipient` |

[004](../../../database/migrations/004_notifications.sql) navbatni, [008](../../../database/migrations/008_notification_delivery.sql) muvaffaqiyatli kanallar ro‘yxatini yaratadi. [Dispatcher](../../../src/Demo.Worker/Services/NotificationWorker.cs) bir urinishda har kanal uchun 15 soniya kutadi. Jami beshtagacha urinish, oraliqlar 30, 60, 120 va 240 soniya. Avvalgi muvaffaqiyatli kanallar saqlangan bo‘lsa qayta yuborilmaydi. Provayder qabul qilgach DB commitdan oldin uzilish bo‘lsa takroriy xabar ehtimoli saqlanadi.

Dastlab yuborish o‘chiq. Yoqishdan oldin yig‘ilgan navbatni va qabul qiluvchini tekshiring. `enterprise.notification` shaxsiy inbox’i alohida ishlaydi. Alertmanager ham o‘z konfiguratsiyasidan foydalanadi.
