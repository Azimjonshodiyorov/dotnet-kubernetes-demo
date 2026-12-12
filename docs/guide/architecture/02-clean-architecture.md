# Clean Architecture va dependency inversion

[← Mundarija](../README.md)

## Nega kerak?
Biznes qoidalarini framework va DBdan mustaqil saqlaydi.

## Vizual ishlash prinsipi
```mermaid
flowchart TD
 WebAPI --> Application --> Domain
 Infrastructure --> Application
 Persistence --> Application
```

## Qanday ishlaydi?
Domain entity/invariant; Application use-case, port, Result; Persistence SQL; Infrastructure tashqi adapter; WebAPI composition root. ProjectReference yo'nalishi tashqaridan ichkariga. Worker ham composition root.

## Yangi loyihada qanday qo'llanadi?
Yangi feature: entity → command/query → validator → repository port → SQL adapter → controller → tests. DTO bilan domain entityni ajrating; avtomatik mapper majburiy emas.

## Qanday tekshiriladi?
Domain assembly tashqi Demo projectlariga reference qilmasin; Application Infrastructurega reference qilmasin.

## Repositorydagi amaliy manba
[Manbani ochish](../../../src/Demo.Application/Schools.cs). Bu fayl namuna yoki amaldagi kod bo'lishi mumkin; [holat jadvali](../STATUS.md) orqali farqlang.
