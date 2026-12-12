# ERD, normalization va schema design

[← Mundarija](../README.md)

## Nega kerak?
Ma'lumotlar yaxlitligi va aniq bog'lanishlar.

## Vizual ishlash prinsipi
```mermaid
flowchart TD
 Region --> Organization --> Enrollment
 Person --> Enrollment
```

## Qanday ishlaydi?
Entity, cardinality, optionality, PK/FK, unique, check, NOT NULL. 1:N child FK; N:M junction composite key. 3NF default, denormalization faqat o'lchangan ehtiyoj uchun. timestamptz UTC, numeric pul uchun.

## Yangi loyihada qanday qo'llanadi?
ref/core/auth/audit/integration/reporting schema chegaralari. FK ustunlarini queryga mos indexlang. Soft delete uniqueness uchun partial unique index. Tenant isolationni composite key yoki RLS bilan loyihalang.

## Qanday tekshiriladi?
Duplicate, orphan, concurrent write, tenant isolation, delete behavior test.

## Repositorydagi amaliy manba
[Manbani ochish](../../../database/examples/enterprise_schema.sql). Bu fayl namuna yoki amaldagi kod bo'lishi mumkin; [holat jadvali](../STATUS.md) orqali farqlang.
