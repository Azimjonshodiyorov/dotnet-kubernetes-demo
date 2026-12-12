# Notification dispatcher
```mermaid
flowchart LR
 RabbitMQ --> Inbox --> NotificationOutbox --> Worker --> Telegram
 Worker --> SMTP
```
Notifications disabled by default. Configure Worker environment Notifications__Enabled=true plus Telegram__Token/Telegram__ChatId or Smtp__Host, Smtp__Port, Smtp__Username, Smtp__Password, Smtp__Recipient. Never commit secrets. Only use approved recipients. Existing migrations need 004_notifications.sql. The dispatcher retries at most five times with exponential delay. Each provider currently shares one delivery record, so partial provider success can cause duplicates; use separate per-provider records for production. Telegram and SMTP are not contacted by default. Invalid RabbitMQ message IDs are routed to a dead queue with publisher confirms; general poison-message handling and broker retry topology remain incomplete.