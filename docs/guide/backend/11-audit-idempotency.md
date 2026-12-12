# Audit va takroriy so‘rov

[RequestAuditMiddleware](../../../src/Demo.WebAPI/Middlewares/RequestAuditMiddleware.cs) POST, PUT, PATCH va DELETE uchun actor, metod, route, status va trace ID yozadi. Bu amal bajarilmasa, javob bekor qilinmaydi. [EnterpriseStore](../../../src/Demo.Persistence/Features/Enterprise/EnterpriseStore.cs) biznes amali va auditni bitta tranzaksiyada saqlaydi. Arxivlash auditi ruxsat berilganini qayd etadi, S3 natijasi alohida.

[IdempotentSchoolCreator](../../../src/Demo.Persistence/Features/Schools/IdempotentSchoolCreator.cs) actor, amal va kalit bo‘yicha yozuvni egallaydi. Validator o‘tgach kiruvchi DTO’ning JSON ko‘rinishidan SHA-256 olinadi. Bir xil kalit va hash eski yozuvni qaytaradi. Hash boshqa bo‘lsa 409. Muddati tugagan kalit 24 soatdan keyin yangi amal sifatida ishlatiladi. Saqlangan satrlar uchun [tozalash namunasi](../../../database/examples/idempotency_cleanup.sql) bor. [Mashq](12-idempotency-lab.md).
