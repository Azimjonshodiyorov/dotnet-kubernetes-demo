# Transaction, MVCC va locking

[← Mundarija](../README.md)

## Nega kerak?
Parallel operatsiyada invariantni saqlaydi.

## Vizual ishlash prinsipi
```mermaid
flowchart TD
 TransactionA --> RowLock --> Commit
 TransactionB --> RowLock
```

## Qanday ishlaydi?
Read committed default; repeatable read snapshot; serializable retry talab qilishi mumkin. FOR UPDATE row lock; SKIP LOCKED queue uchun, odatiy report uchun emas. Transaction qisqa bo'lsin.

## Yangi loyihada qanday qo'llanadi?
Bir xil tartibda lock oling. statement_timeout/lock_timeout ni use case bo'yicha belgilang. Deadlock 40P01 va serialization 40001 bo'lsa butun idempotent transactionni bounded retry qiling.

## Qanday tekshiriladi?
Ikki sessionda lock wait, deadlock va rollback lab; production sessionni review siz terminate qilmang.

## Repositorydagi amaliy manba
[Manbani ochish](../../../database/examples/performance.sql). Bu fayl namuna yoki amaldagi kod bo'lishi mumkin; [holat jadvali](../STATUS.md) orqali farqlang.
