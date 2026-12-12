# RabbitMQ, Outbox, Inbox va DLQ

[← Mundarija](../README.md)

## Nega kerak?
DB commit va asinxron delivery orasidagi yo'qotish xavfini kamaytiradi.

## Vizual ishlash prinsipi
```mermaid
flowchart TD
 DB --> Publisher --> Broker --> Consumer --> Inbox
```

## Qanday ishlaydi?
Transactional outbox atomar DB write; publisher confirm; consumer ACK commitdan keyin; unique event ID dedup. At-least-once duplicate mumkin. Ordering per aggregate kerak bo'lsa partition/sequence.

## Yangi loyihada qanday qo'llanadi?
Durable queue, persistent messages, prefetch, retry with backoff, poison event DLQ. Publisher va consumer alohida workload bo'lsa KEDA consumerga ishlaydi. Demo ikkalasini bitta workerda bajaradi.

## Qanday tekshiriladi?
Broker down, crash before ACK, duplicate, malformed message, queue backlog test.

## Repositorydagi amaliy manba
[Manbani ochish](../../../src/Demo.Worker/Program.cs). Bu fayl namuna yoki amaldagi kod bo'lishi mumkin; [holat jadvali](../STATUS.md) orqali farqlang.
